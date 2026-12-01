using System;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothCpuSolver : IClothSolver
    {
        // dt * 周波数 がちょうど整数のとき、float の丸めで 1 つ多くステップを回さないための余り。
        private const float StepRoundingTolerance = 1e-3f;

        private readonly ClothCollisionSpec _collision;
        private readonly bool _lightweight;
        private ClothMotionSpec _motion;
        private float3 _gravity;
        private float4x4 _worldTransform = float4x4.identity;
        private float4x4 _steppedWorldTransform = float4x4.identity;
        private bool _hasHistory;
        private bool _disposed;
        private bool _solvesSelfCollision;
        private ClothOtherClothShape _others = ClothOtherClothShape.Empty;
        private ClothSelfCollision _selfCollision;

        private NativeArray<float3> _positions;
        private NativeArray<float3> _velocities;
        private NativeArray<float3> _previousTargets;
        private NativeArray<float3> _substepTargets;
        private NativeArray<float3> _substepStarts;
        private NativeArray<float> _inverseMasses;
        private NativeArray<float> _maxDistances;
        private NativeArray<float> _shapeLambdas;
        private NativeArray<ClothStretchConstraint> _stretchConstraints;
        private NativeArray<float> _stretchLambdas;
        private NativeArray<ClothBendConstraint> _bendConstraints;
        private NativeArray<float> _bendLambdas;
        private NativeArray<ClothColliderShape> _noColliders;

        public ClothCpuSolver(ClothCollisionSpec collision = null, bool lightweight = ClothPart.DefaultLightweight)
        {
            _collision = (collision ?? new ClothCollisionSpec()).Clone();
            _collision.Validate();
            _lightweight = lightweight;
            _gravity = Physics.gravity;
        }

        public ClothCpuSolver(ClothPart part)
            : this(RequirePart(part).Collision, part.Lightweight)
        {
        }

        public ClothSolverKind Kind => ClothSolverKind.Cpu;

        public bool IsInitialized { get; private set; }

        public int ParticleCount => IsInitialized ? _positions.Length : 0;

        public bool Lightweight => _lightweight;

        public bool SolvesSelfCollision => IsInitialized && _solvesSelfCollision;

        public int SelfContactCount => IsInitialized ? _selfCollision.ContactCount : 0;

        // 重力の倍率は ClothMotionSpec に、向きと強さはプロジェクトの Physics の設定に置くので、既定は Physics.gravity を読む。
        public float3 Gravity
        {
            get => _gravity;
            set
            {
                if (!math.all(math.isfinite(value)))
                {
                    throw new ArgumentOutOfRangeException(nameof(Gravity), value, "must be finite");
                }

                _gravity = value;
            }
        }

        public void Initialize(ClothCookedData cooked, ClothMotionSpec motion)
        {
            ThrowIfDisposed();
            if (cooked == null)
            {
                throw new ArgumentNullException(nameof(cooked));
            }

            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            cooked.Validate();
            motion.Validate();
            var count = cooked.ParticleCount;
            if (count == 0)
            {
                throw new ArgumentException($"cooked cloth '{cooked.PartId}' has no particles", nameof(cooked));
            }

            Release();
            try
            {
                Allocate(cooked, motion);
            }
            catch
            {
                Release();
                throw;
            }

            _motion = motion.Clone();
            _hasHistory = false;
            IsInitialized = true;
        }

        public void SetWorldTransform(float4x4 localToWorld)
        {
            ThrowIfDisposed();
            if (!math.all(math.isfinite(localToWorld.c0)) || !math.all(math.isfinite(localToWorld.c1))
                || !math.all(math.isfinite(localToWorld.c2)) || !math.all(math.isfinite(localToWorld.c3)))
            {
                throw new ArgumentException("the world transform must be finite", nameof(localToWorld));
            }

            if (math.abs(math.determinant(localToWorld)) <= float.Epsilon)
            {
                throw new ArgumentException("the world transform must be invertible", nameof(localToWorld));
            }

            _worldTransform = localToWorld;
            if (IsInitialized)
            {
                _selfCollision.RestThickness = ClothSelfCollisionMath.LocalThickness(_collision.Thickness, localToWorld);
            }
        }

        public void SetOtherCloths(NativeArray<float3> restPositions, NativeArray<int3> triangles)
        {
            ThrowIfDisposed();
            _others = ClothSelfCollisionTopology.OtherCloths(restPositions, triangles);
            if (IsInitialized)
            {
                _selfCollision.SetOthers(Others.Triangles, Others.Edges, Others.RestPositions);
            }
        }

        public void SetOtherClothPositions(NativeArray<float3> worldPositions)
        {
            ThrowIfDisposed();
            ClothSelfCollisionTopology.CheckOtherPositions(worldPositions, _others);
            if (IsInitialized && Others.ParticleCount > 0)
            {
                _selfCollision.MoveOthers(worldPositions);
            }
        }

        public void Step(float deltaTime, NativeArray<float3> skinnedWorldPositions, NativeArray<ClothColliderShape> worldColliders)
        {
            ThrowIfDisposed();
            if (!IsInitialized)
            {
                throw new InvalidOperationException("the cloth solver is not initialized");
            }

            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "must be finite and not negative");
            }

            if (!skinnedWorldPositions.IsCreated || skinnedWorldPositions.Length != _positions.Length)
            {
                throw new ArgumentException(
                    $"expected {_positions.Length} skinned positions but got {(skinnedWorldPositions.IsCreated ? skinnedWorldPositions.Length : 0)}",
                    nameof(skinnedWorldPositions));
            }

            if (_hasHistory && deltaTime == 0f)
            {
                return;
            }

            // Time.deltaTime は Time.maximumDeltaTime で頭打ちになるので、ここでは長いフレームを削らずにステップを増やす。
            var steps = deltaTime > 0f
                ? math.max(1, (int)math.ceil(deltaTime * _motion.TargetFrequency - StepRoundingTolerance))
                : 0;
            var substeps = _motion.Substeps;
            var job = new ClothCpuStepJob
            {
                Settings = new ClothCpuStepSettings
                {
                    Steps = steps,
                    Substeps = substeps,
                    Iterations = _motion.Iterations,
                    SubstepDeltaTime = steps > 0 ? deltaTime / (steps * substeps) : 0f,
                    Gravity = _gravity * _motion.GravityScale,
                    Damping = _motion.Damping,
                    StretchCompliance = _motion.StretchCompliance,
                    BendCompliance = _motion.BendCompliance,
                    ShapeCompliance = _motion.ShapeCompliance,
                    Thickness = _collision.Thickness,
                    Friction = _collision.Friction,
                    SolveBend = !_lightweight,
                    SolveSelfCollision = _solvesSelfCollision,
                    HasHistory = _hasHistory,
                    WorldFollow = 1f - _motion.WorldInertiaScale,
                    LocalFollow = 1f - _motion.LocalInertiaScale,
                    WorldDelta = math.mul(_worldTransform, math.inverse(_steppedWorldTransform)),
                },
                Targets = skinnedWorldPositions,
                InverseMasses = _inverseMasses,
                MaxDistances = _maxDistances,
                StretchConstraints = _stretchConstraints,
                BendConstraints = _bendConstraints,
                Colliders = worldColliders.IsCreated ? worldColliders : _noColliders,
                Positions = _positions,
                Velocities = _velocities,
                PreviousTargets = _previousTargets,
                SubstepTargets = _substepTargets,
                SubstepStarts = _substepStarts,
                StretchLambdas = _stretchLambdas,
                BendLambdas = _bendLambdas,
                ShapeLambdas = _shapeLambdas,
                SelfCollision = _selfCollision,
            };

            // 呼ぶ側の配列を Job が読むので、返る前に終わらせる。
            job.Schedule().Complete();
            _steppedWorldTransform = _worldTransform;
            _hasHistory = true;
        }

        public bool TryCopyPositions(NativeArray<float3> destination)
        {
            ThrowIfDisposed();
            if (!IsInitialized || !_hasHistory)
            {
                return false;
            }

            if (!destination.IsCreated || destination.Length != _positions.Length)
            {
                throw new ArgumentException(
                    $"expected room for {_positions.Length} positions but got {(destination.IsCreated ? destination.Length : 0)}",
                    nameof(destination));
            }

            NativeArray<float3>.Copy(_positions, destination);
            return true;
        }

        public void Dispose()
        {
            Release();
            _disposed = true;
        }

        private ClothOtherClothShape Others => _solvesSelfCollision ? _others : ClothOtherClothShape.Empty;

        private void Allocate(ClothCookedData cooked, ClothMotionSpec motion)
        {
            var count = cooked.ParticleCount;
            _positions = new NativeArray<float3>(count, Allocator.Persistent);
            _velocities = new NativeArray<float3>(count, Allocator.Persistent);
            _previousTargets = new NativeArray<float3>(count, Allocator.Persistent);
            _substepTargets = new NativeArray<float3>(count, Allocator.Persistent);
            _substepStarts = new NativeArray<float3>(count, Allocator.Persistent);
            _inverseMasses = new NativeArray<float>(count, Allocator.Persistent);
            _maxDistances = new NativeArray<float>(count, Allocator.Persistent);
            _shapeLambdas = new NativeArray<float>(count, Allocator.Persistent);
            for (var i = 0; i < count; i++)
            {
                var pin = cooked.ParticlePinWeights[i];
                _positions[i] = cooked.ParticlePositions[i];
                _previousTargets[i] = cooked.ParticlePositions[i];
                _inverseMasses[i] = pin > 0f ? 1f : 0f;
                _maxDistances[i] = motion.MaxDistance * pin;
            }

            var stretch = cooked.StretchConstraints;
            _stretchConstraints = new NativeArray<ClothStretchConstraint>(stretch.Count, Allocator.Persistent);
            _stretchLambdas = new NativeArray<float>(stretch.Count, Allocator.Persistent);
            for (var i = 0; i < stretch.Count; i++)
            {
                _stretchConstraints[i] = stretch[i];
            }

            var bend = cooked.BendConstraints;
            _bendConstraints = new NativeArray<ClothBendConstraint>(bend.Count, Allocator.Persistent);
            _bendLambdas = new NativeArray<float>(bend.Count, Allocator.Persistent);
            for (var i = 0; i < bend.Count; i++)
            {
                _bendConstraints[i] = bend[i];
            }

            _noColliders = new NativeArray<ClothColliderShape>(0, Allocator.Persistent);

            var triangles = ClothSelfCollisionTopology.Triangles(cooked.ParticleTriangles, count);
            _solvesSelfCollision = _collision.SelfCollision && !_lightweight && triangles.Length > 0;
            if (!_solvesSelfCollision)
            {
                triangles = Array.Empty<int3>();
            }

            var rest = new float3[_solvesSelfCollision ? count : 0];
            for (var i = 0; i < rest.Length; i++)
            {
                rest[i] = cooked.ParticlePositions[i];
            }

            _selfCollision = ClothSelfCollision.Create(triangles, ClothSelfCollisionTopology.Edges(triangles), rest, _collision.Thickness);
            _selfCollision.SetOthers(Others.Triangles, Others.Edges, Others.RestPositions);
            _selfCollision.RestThickness = ClothSelfCollisionMath.LocalThickness(_collision.Thickness, _worldTransform);
        }

        private void Release()
        {
            IsInitialized = false;
            _hasHistory = false;
            DisposeIfCreated(ref _positions);
            DisposeIfCreated(ref _velocities);
            DisposeIfCreated(ref _previousTargets);
            DisposeIfCreated(ref _substepTargets);
            DisposeIfCreated(ref _substepStarts);
            DisposeIfCreated(ref _inverseMasses);
            DisposeIfCreated(ref _maxDistances);
            DisposeIfCreated(ref _shapeLambdas);
            DisposeIfCreated(ref _stretchConstraints);
            DisposeIfCreated(ref _stretchLambdas);
            DisposeIfCreated(ref _bendConstraints);
            DisposeIfCreated(ref _bendLambdas);
            DisposeIfCreated(ref _noColliders);
            _selfCollision.Dispose();
            _selfCollision = default;
            _solvesSelfCollision = false;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ClothCpuSolver));
            }
        }

        private static void DisposeIfCreated<T>(ref NativeArray<T> array)
            where T : struct
        {
            if (array.IsCreated)
            {
                array.Dispose();
            }

            array = default;
        }

        private static ClothPart RequirePart(ClothPart part)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            part.Validate();
            return part;
        }
    }
}

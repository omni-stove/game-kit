using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct ClothGpuSkinWeight
    {
        public int4 Bones;
        public float4 Weights;
    }

    public sealed class ClothGpuSolver : IClothSolver
    {
        // dt * 周波数 がちょうど整数のとき、float の丸めで 1 つ多くステップを回さないための余り。CPU 版と同じ値にしてステップ数をそろえる。
        private const float StepRoundingTolerance = 1e-3f;
        private const int MatrixStride = 64;

        // GpuAsync では布をまとめて 1 つの CommandBuffer に積むので、Profiler の GPU 時間を布 1 つずつに分けられるよう名前を付けて囲む。
        public const string ProfilerSampleName = nameof(ClothGpuSolver);

        private readonly ClothCollisionSpec _collision;
        private readonly bool _lightweight;
        private readonly ClothGpuKernels _kernels;
        private readonly ClothGpuScheduler _scheduler;
        private readonly CommandBuffer _commands;
        private ClothMotionSpec _motion;
        private ClothCookedData _cooked;
        private float3 _gravity;
        private float4x4 _worldTransform = float4x4.identity;
        private float4x4 _steppedWorldTransform = float4x4.identity;
        private bool _hasHistory;
        private bool _disposed;
        private int _particleCount;
        private int _boneCount;
        private ClothConstraintColors _stretchColors = ClothConstraintColors.Empty;
        private ClothConstraintColors _bendColors = ClothConstraintColors.Empty;
        private float3[] _readback = Array.Empty<float3>();
        private ClothGpuMeshOutput _output;
        private ClothOtherClothShape _others = ClothOtherClothShape.Empty;
        private ClothSelfCollisionGpu _selfCollision;

        private GraphicsBuffer _restPositions;
        private GraphicsBuffer _skinWeights;
        private GraphicsBuffer _skinMatrices;
        private GraphicsBuffer _targets;
        private GraphicsBuffer _inverseMasses;
        private GraphicsBuffer _maxDistances;
        private GraphicsBuffer _stretchConstraints;
        private GraphicsBuffer _bendConstraints;
        private GraphicsBuffer _colliders;
        private GraphicsBuffer _positions;
        private GraphicsBuffer _velocities;
        private GraphicsBuffer _previousTargets;
        private GraphicsBuffer _substepTargets;
        private GraphicsBuffer _substepStarts;
        private GraphicsBuffer _shapeLambdas;
        private GraphicsBuffer _stretchLambdas;
        private GraphicsBuffer _bendLambdas;

        private ClothGpuSolver(ClothCollisionSpec collision, bool lightweight, ClothGpuKernels kernels, ClothGpuScheduler scheduler)
        {
            _collision = collision;
            _lightweight = lightweight;
            _kernels = kernels;
            _scheduler = scheduler;
            _gravity = Physics.gravity;
            _commands = new CommandBuffer { name = nameof(ClothGpuSolver) };
        }

        public ClothSolverKind Kind => _scheduler != null ? ClothSolverKind.GpuAsync : ClothSolverKind.Gpu;

        public ClothGpuScheduler Scheduler => _scheduler;

        public bool IsInitialized { get; private set; }

        public int ParticleCount => IsInitialized ? _particleCount : 0;

        public bool Lightweight => _lightweight;

        // 骨の行列を受け取る StepSkinned が読む骨の数。Cooker の重みが指す最も大きい骨の番号 + 1。
        public int BoneCount => IsInitialized ? _boneCount : 0;

        public bool HasMeshOutput => _output != null;

        public bool SolvesSelfCollision => IsInitialized && _selfCollision != null;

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

        public static ClothGpuAvailability CheckAvailability(ClothGpuShaders shaders = null)
        {
            return ClothGpuKernels.TryResolve(shaders, out _);
        }

        public static bool TryCreate(
            ClothCollisionSpec collision,
            bool lightweight,
            ClothGpuShaders shaders,
            out ClothGpuSolver solver,
            out ClothGpuAvailability availability)
        {
            return TryCreate(collision, lightweight, shaders, null, out solver, out availability);
        }

        // Compute Shader が使えない環境では例外ではなく false を返し、呼ぶ側が ClothCpuSolver に戻れるようにする。
        // 複数の布を 1 つの CommandBuffer にまとめて流すため、scheduler を渡した布はその場で流さず scheduler に積む。
        public static bool TryCreate(
            ClothCollisionSpec collision,
            bool lightweight,
            ClothGpuShaders shaders,
            ClothGpuScheduler scheduler,
            out ClothGpuSolver solver,
            out ClothGpuAvailability availability)
        {
            if (scheduler != null && scheduler.IsDisposed)
            {
                throw new ObjectDisposedException(nameof(ClothGpuScheduler));
            }

            var spec = (collision ?? new ClothCollisionSpec()).Clone();
            spec.Validate();
            solver = null;
            availability = ClothGpuKernels.TryResolve(shaders, out var kernels);
            if (availability != ClothGpuAvailability.Available)
            {
                return false;
            }

            solver = new ClothGpuSolver(spec, lightweight, kernels, scheduler);
            return true;
        }

        public static bool TryCreate(ClothPart part, ClothGpuShaders shaders, out ClothGpuSolver solver, out ClothGpuAvailability availability)
        {
            return TryCreate(part, shaders, null, out solver, out availability);
        }

        public static bool TryCreate(
            ClothPart part,
            ClothGpuShaders shaders,
            ClothGpuScheduler scheduler,
            out ClothGpuSolver solver,
            out ClothGpuAvailability availability)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            part.Validate();
            return TryCreate(part.Collision, part.Lightweight, shaders, scheduler, out solver, out availability);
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
            if (cooked.ParticleCount == 0)
            {
                throw new ArgumentException($"cooked cloth '{cooked.PartId}' has no particles", nameof(cooked));
            }

            var stretchColors = ClothConstraintColoring.Color(cooked.StretchConstraints, cooked.ParticleCount);
            var bendColors = ClothConstraintColoring.Color(cooked.BendConstraints, cooked.ParticleCount);
            Release();
            try
            {
                Allocate(cooked, motion, stretchColors, bendColors);
            }
            catch
            {
                Release();
                throw;
            }

            _stretchColors = stretchColors;
            _bendColors = bendColors;
            _motion = motion.Clone();
            _cooked = cooked;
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
            if (_selfCollision != null)
            {
                _selfCollision.RestThickness = ClothSelfCollisionMath.LocalThickness(_collision.Thickness, localToWorld);
            }
        }

        public void SetOtherCloths(NativeArray<float3> restPositions, NativeArray<int3> triangles)
        {
            ThrowIfDisposed();
            _others = ClothSelfCollisionTopology.OtherCloths(restPositions, triangles);
            if (_selfCollision != null)
            {
                // 記録の中の命令は流すまで前のバッファを指すので、差し替える前に流し切る。
                _scheduler?.Settle(this);
                _selfCollision.SetOthers(_others);
            }
        }

        public void SetOtherClothPositions(NativeArray<float3> worldPositions)
        {
            ThrowIfDisposed();
            ClothSelfCollisionTopology.CheckOtherPositions(worldPositions, _others);
            if (_selfCollision != null && _others.ParticleCount > 0)
            {
                _selfCollision.MoveOthers(worldPositions);
            }
        }

        public void Step(float deltaTime, NativeArray<float3> skinnedWorldPositions, NativeArray<ClothColliderShape> worldColliders)
        {
            CheckStep(deltaTime);
            if (!skinnedWorldPositions.IsCreated || skinnedWorldPositions.Length != _particleCount)
            {
                throw new ArgumentException(
                    $"expected {_particleCount} skinned positions but got {(skinnedWorldPositions.IsCreated ? skinnedWorldPositions.Length : 0)}",
                    nameof(skinnedWorldPositions));
            }

            if (_hasHistory && deltaTime == 0f)
            {
                return;
            }

            _scheduler?.PrepareUpload(this);
            _targets.SetData(skinnedWorldPositions);
            Simulate(deltaTime, worldColliders, false);
        }

        // 行列は骨の localToWorldMatrix にメッシュの bindpose を掛けたもの。粒子の目標位置を GPU で出すので、CPU でスキンした位置は要らない。
        public void StepSkinned(float deltaTime, NativeArray<float4x4> skinMatrices, NativeArray<ClothColliderShape> worldColliders)
        {
            CheckStep(deltaTime);
            if (!skinMatrices.IsCreated || skinMatrices.Length < _boneCount)
            {
                throw new ArgumentException(
                    $"expected at least {_boneCount} skin matrices but got {(skinMatrices.IsCreated ? skinMatrices.Length : 0)}",
                    nameof(skinMatrices));
            }

            if (_hasHistory && deltaTime == 0f)
            {
                return;
            }

            _scheduler?.PrepareUpload(this);
            if (_skinMatrices == null || _skinMatrices.count < skinMatrices.Length)
            {
                ClothGpuIds.Release(ref _skinMatrices);
                _skinMatrices = new GraphicsBuffer(GraphicsBuffer.Target.Structured, math.max(1, skinMatrices.Length), MatrixStride);
            }

            if (skinMatrices.Length > 0)
            {
                _skinMatrices.SetData(skinMatrices);
            }

            Simulate(deltaTime, worldColliders, true);
        }

        public bool TryCopyPositions(NativeArray<float3> destination)
        {
            ThrowIfDisposed();
            if (!IsInitialized || !_hasHistory)
            {
                return false;
            }

            if (!destination.IsCreated || destination.Length != _particleCount)
            {
                throw new ArgumentException(
                    $"expected room for {_particleCount} positions but got {(destination.IsCreated ? destination.Length : 0)}",
                    nameof(destination));
            }

            _scheduler?.Settle(this);

            // GraphicsBuffer.GetData は NativeArray を受け取らないので、使い回す配列を挟む。
            _positions.GetData(_readback, 0, 0, _particleCount);
            destination.CopyFrom(_readback);
            return true;
        }

        // 描画頂点をメッシュの中の座標で頂点バッファへ書く。座標は SetWorldTransform に渡した行列で戻すので、メッシュを描くものの行列を渡す。
        public void AttachMesh(Mesh mesh)
        {
            ThrowIfDisposed();
            if (!IsInitialized)
            {
                throw new InvalidOperationException("the cloth solver is not initialized");
            }

            DetachMesh();
            _output = ClothGpuMeshOutput.Create(mesh, _cooked);
        }

        public void DetachMesh()
        {
            if (_output == null)
            {
                return;
            }

            _scheduler?.Settle(this);
            _output.Dispose();
            _output = null;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Release();
            ClothGpuIds.Release(ref _skinMatrices);
            ClothGpuIds.Release(ref _colliders);
            _commands.Release();
            _disposed = true;
        }

        private void CheckStep(float deltaTime)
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
        }

        private void Simulate(float deltaTime, NativeArray<ClothColliderShape> worldColliders, bool skin)
        {
            var colliderCount = UploadColliders(worldColliders);
            _selfCollision?.UploadOthers();

            // Time.deltaTime は Time.maximumDeltaTime で頭打ちになるので、ここでは長いフレームを削らずにステップを増やす。
            var steps = deltaTime > 0f
                ? math.max(1, (int)math.ceil(deltaTime * _motion.TargetFrequency - StepRoundingTolerance))
                : 0;
            var substeps = _motion.Substeps;
            var total = steps * substeps;
            var h = steps > 0 ? deltaTime / total : 0f;
            var hSq = h * h;
            var solveBend = !_lightweight;

            // scheduler の CommandBuffer にはほかの布の記録が先に積まれているので、消さずに後ろへ足す。
            var cmd = _scheduler != null ? _scheduler.Commands : _commands;
            if (_scheduler == null)
            {
                cmd.Clear();
            }

            cmd.BeginSample(ProfilerSampleName);
            if (skin)
            {
                RecordSkinning(cmd);
            }

            var shader = _kernels.Simulation;
            BindSimulation(cmd);
            cmd.SetComputeIntParam(shader, ClothGpuIds.ParticleCount, _particleCount);
            cmd.SetComputeIntParam(shader, ClothGpuIds.ColliderCount, colliderCount);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.SubstepDeltaTime, h);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.Damping, _motion.Damping);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.ShapeAlpha, _motion.ShapeCompliance / hSq);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.Thickness, _collision.Thickness);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.Friction, _collision.Friction);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.WorldFollow, 1f - _motion.WorldInertiaScale);
            cmd.SetComputeFloatParam(shader, ClothGpuIds.LocalFollow, 1f - _motion.LocalInertiaScale);
            var gravity = _gravity * _motion.GravityScale;
            cmd.SetComputeVectorParam(shader, ClothGpuIds.Gravity, new Vector4(gravity.x, gravity.y, gravity.z, 0f));
            cmd.SetComputeMatrixParam(shader, ClothGpuIds.WorldDelta, math.mul(_worldTransform, math.inverse(_steppedWorldTransform)));

            var particleGroups = ClothGpuIds.Groups(_particleCount);
            cmd.DispatchCompute(shader, _hasHistory ? _kernels.CarryOver : _kernels.Snap, particleGroups, 1, 1);
            if (total > 0)
            {
                _selfCollision?.RecordOtherTrees(cmd);
            }

            var stretchAlpha = _motion.StretchCompliance / hSq;
            var bendAlpha = _motion.BendCompliance / hSq;
            for (var k = 0; k < total; k++)
            {
                cmd.SetComputeIntParam(shader, ClothGpuIds.IsLastSubstep, k == total - 1 ? 1 : 0);
                cmd.SetComputeFloatParam(shader, ClothGpuIds.SubstepT, (float)(k + 1) / total);
                cmd.DispatchCompute(shader, _kernels.Integrate, particleGroups, 1, 1);
                ClearLambdas(cmd, _stretchLambdas, _stretchColors.ConstraintCount);
                if (solveBend)
                {
                    ClearLambdas(cmd, _bendLambdas, _bendColors.ConstraintCount);
                }

                _selfCollision?.RecordGather(cmd, _positions, _substepStarts, _inverseMasses);
                for (var iteration = 0; iteration < _motion.Iterations; iteration++)
                {
                    SolveColored(cmd, _kernels.SolveStretch, _stretchColors, stretchAlpha);
                    if (solveBend)
                    {
                        SolveColored(cmd, _kernels.SolveBend, _bendColors, bendAlpha);
                    }

                    cmd.DispatchCompute(shader, _kernels.SolveParticles, particleGroups, 1, 1);
                    _selfCollision?.RecordSolve(cmd, _positions, _inverseMasses);
                }

                cmd.DispatchCompute(shader, _kernels.UpdateVelocities, particleGroups, 1, 1);
            }

            cmd.DispatchCompute(shader, _kernels.StoreTargets, particleGroups, 1, 1);
            _output?.Record(cmd, _kernels, _positions, math.inverse(_worldTransform));
            cmd.EndSample(ProfilerSampleName);

            if (_scheduler != null)
            {
                _scheduler.Submit(this);
            }
            else
            {
                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }

            _steppedWorldTransform = _worldTransform;
            _hasHistory = true;
        }

        private void RecordSkinning(CommandBuffer cmd)
        {
            var shader = _kernels.Skinning;
            var kernel = _kernels.Skin;
            cmd.SetComputeIntParam(shader, ClothGpuIds.ParticleCount, _particleCount);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.RestPositions, _restPositions);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.SkinWeights, _skinWeights);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.SkinMatrices, _skinMatrices);
            cmd.SetComputeBufferParam(shader, kernel, ClothGpuIds.Targets, _targets);
            cmd.DispatchCompute(shader, kernel, ClothGpuIds.Groups(_particleCount), 1, 1);
        }

        // 同じ色の拘束は粒子を共有しないので 1 回の dispatch で並列に解ける。色の順は CPU 版で拘束を解く順に当たる。
        private void SolveColored(CommandBuffer cmd, int kernel, ClothConstraintColors colors, float alpha)
        {
            var shader = _kernels.Simulation;
            cmd.SetComputeFloatParam(shader, ClothGpuIds.Alpha, alpha);
            for (var group = 0; group < colors.GroupCount; group++)
            {
                var length = colors.GroupLength(group);
                cmd.SetComputeIntParam(shader, ClothGpuIds.ConstraintOffset, colors.GroupStart(group));
                cmd.SetComputeIntParam(shader, ClothGpuIds.ConstraintCount, length);
                cmd.DispatchCompute(shader, kernel, ClothGpuIds.Groups(length), 1, 1);
            }
        }

        private void ClearLambdas(CommandBuffer cmd, GraphicsBuffer lambdas, int count)
        {
            if (count == 0)
            {
                return;
            }

            var shader = _kernels.Simulation;
            cmd.SetComputeIntParam(shader, ClothGpuIds.LambdaCount, count);
            cmd.SetComputeBufferParam(shader, _kernels.ClearLambdas, ClothGpuIds.Lambdas, lambdas);
            cmd.DispatchCompute(shader, _kernels.ClearLambdas, ClothGpuIds.Groups(count), 1, 1);
        }

        // Compute Shader の欄は布どうしで共有するので、Initialize で一度だけ付けず、毎ステップ CommandBuffer に積む。
        private void BindSimulation(CommandBuffer cmd)
        {
            var shader = _kernels.Simulation;

            var snap = _kernels.Snap;
            cmd.SetComputeBufferParam(shader, snap, ClothGpuIds.Targets, _targets);
            cmd.SetComputeBufferParam(shader, snap, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, snap, ClothGpuIds.Velocities, _velocities);
            cmd.SetComputeBufferParam(shader, snap, ClothGpuIds.PreviousTargets, _previousTargets);

            var carry = _kernels.CarryOver;
            cmd.SetComputeBufferParam(shader, carry, ClothGpuIds.Targets, _targets);
            cmd.SetComputeBufferParam(shader, carry, ClothGpuIds.InverseMasses, _inverseMasses);
            cmd.SetComputeBufferParam(shader, carry, ClothGpuIds.MaxDistances, _maxDistances);
            cmd.SetComputeBufferParam(shader, carry, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, carry, ClothGpuIds.Velocities, _velocities);
            cmd.SetComputeBufferParam(shader, carry, ClothGpuIds.PreviousTargets, _previousTargets);

            var integrate = _kernels.Integrate;
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.Targets, _targets);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.InverseMasses, _inverseMasses);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.Velocities, _velocities);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.PreviousTargets, _previousTargets);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.SubstepTargets, _substepTargets);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.SubstepStarts, _substepStarts);
            cmd.SetComputeBufferParam(shader, integrate, ClothGpuIds.ShapeLambdas, _shapeLambdas);

            var stretch = _kernels.SolveStretch;
            cmd.SetComputeBufferParam(shader, stretch, ClothGpuIds.StretchConstraints, _stretchConstraints);
            cmd.SetComputeBufferParam(shader, stretch, ClothGpuIds.InverseMasses, _inverseMasses);
            cmd.SetComputeBufferParam(shader, stretch, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, stretch, ClothGpuIds.StretchLambdas, _stretchLambdas);

            var bend = _kernels.SolveBend;
            cmd.SetComputeBufferParam(shader, bend, ClothGpuIds.BendConstraints, _bendConstraints);
            cmd.SetComputeBufferParam(shader, bend, ClothGpuIds.InverseMasses, _inverseMasses);
            cmd.SetComputeBufferParam(shader, bend, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, bend, ClothGpuIds.BendLambdas, _bendLambdas);

            var particles = _kernels.SolveParticles;
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.InverseMasses, _inverseMasses);
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.MaxDistances, _maxDistances);
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.Colliders, _colliders);
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.SubstepTargets, _substepTargets);
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.SubstepStarts, _substepStarts);
            cmd.SetComputeBufferParam(shader, particles, ClothGpuIds.ShapeLambdas, _shapeLambdas);

            var velocities = _kernels.UpdateVelocities;
            cmd.SetComputeBufferParam(shader, velocities, ClothGpuIds.InverseMasses, _inverseMasses);
            cmd.SetComputeBufferParam(shader, velocities, ClothGpuIds.Positions, _positions);
            cmd.SetComputeBufferParam(shader, velocities, ClothGpuIds.Velocities, _velocities);
            cmd.SetComputeBufferParam(shader, velocities, ClothGpuIds.SubstepStarts, _substepStarts);

            var store = _kernels.StoreTargets;
            cmd.SetComputeBufferParam(shader, store, ClothGpuIds.Targets, _targets);
            cmd.SetComputeBufferParam(shader, store, ClothGpuIds.PreviousTargets, _previousTargets);
        }

        private int UploadColliders(NativeArray<ClothColliderShape> worldColliders)
        {
            var count = worldColliders.IsCreated ? worldColliders.Length : 0;
            if (_colliders == null || _colliders.count < count)
            {
                ClothGpuIds.Release(ref _colliders);
                _colliders = ClothGpuIds.Structured<ClothColliderShape>(math.ceilpow2(math.max(1, count)));
            }

            if (count > 0)
            {
                _colliders.SetData(worldColliders);
            }

            return count;
        }

        private void Allocate(
            ClothCookedData cooked,
            ClothMotionSpec motion,
            ClothConstraintColors stretchColors,
            ClothConstraintColors bendColors)
        {
            var count = cooked.ParticleCount;
            var rest = new float3[count];
            var inverseMasses = new float[count];
            var maxDistances = new float[count];
            var skinWeights = new ClothGpuSkinWeight[count];
            var maxBone = 0;
            for (var i = 0; i < count; i++)
            {
                var pin = cooked.ParticlePinWeights[i];
                var w = cooked.ParticleSkinWeights[i];
                rest[i] = cooked.ParticlePositions[i];
                inverseMasses[i] = pin > 0f ? 1f : 0f;
                maxDistances[i] = motion.MaxDistance * pin;
                skinWeights[i] = new ClothGpuSkinWeight
                {
                    Bones = new int4(w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3),
                    Weights = new float4(w.weight0, w.weight1, w.weight2, w.weight3),
                };

                var bones = skinWeights[i].Bones;
                if (math.cmin(bones) < 0)
                {
                    throw new ArgumentException($"cooked cloth '{cooked.PartId}' particle {i} has a negative bone index", nameof(cooked));
                }

                // 重みが 0 の骨も GPU は行列を読むので、範囲外を読まないよう重みに関わらず数に入れる。
                maxBone = math.max(maxBone, math.cmax(bones));
            }

            _particleCount = count;
            _boneCount = maxBone + 1;
            _readback = new float3[count];

            _restPositions = Upload(rest);
            _skinWeights = Upload(skinWeights);
            _targets = Upload(rest);
            _inverseMasses = Upload(inverseMasses);
            _maxDistances = Upload(maxDistances);
            _positions = Upload(rest);
            _previousTargets = Upload(rest);
            _velocities = Upload(new float3[count]);
            _substepTargets = ClothGpuIds.Structured<float3>(count);
            _substepStarts = ClothGpuIds.Structured<float3>(count);
            _shapeLambdas = ClothGpuIds.Structured<float>(count);

            _stretchConstraints = Upload(ClothConstraintColoring.Reorder(cooked.StretchConstraints, stretchColors));
            _stretchLambdas = ClothGpuIds.Structured<float>(stretchColors.ConstraintCount);
            _bendConstraints = Upload(ClothConstraintColoring.Reorder(cooked.BendConstraints, bendColors));
            _bendLambdas = ClothGpuIds.Structured<float>(bendColors.ConstraintCount);

            var triangles = ClothSelfCollisionTopology.Triangles(cooked.ParticleTriangles, count);
            if (_collision.SelfCollision && !_lightweight && triangles.Length > 0)
            {
                _selfCollision = new ClothSelfCollisionGpu(
                    _kernels.SelfCollision,
                    triangles,
                    ClothSelfCollisionTopology.Edges(triangles),
                    rest,
                    _collision.Thickness);
                _selfCollision.SetOthers(_others);
                _selfCollision.RestThickness = ClothSelfCollisionMath.LocalThickness(_collision.Thickness, _worldTransform);
            }
        }

        private static GraphicsBuffer Upload<T>(T[] data)
            where T : struct
        {
            var buffer = ClothGpuIds.Structured<T>(data.Length);
            if (data.Length > 0)
            {
                buffer.SetData(data);
            }

            return buffer;
        }

        private void Release()
        {
            _scheduler?.Settle(this);
            IsInitialized = false;
            _hasHistory = false;
            _particleCount = 0;
            _boneCount = 0;
            _cooked = null;
            _stretchColors = ClothConstraintColors.Empty;
            _bendColors = ClothConstraintColors.Empty;
            DetachMesh();
            ClothGpuIds.Release(ref _restPositions);
            ClothGpuIds.Release(ref _skinWeights);
            ClothGpuIds.Release(ref _targets);
            ClothGpuIds.Release(ref _inverseMasses);
            ClothGpuIds.Release(ref _maxDistances);
            ClothGpuIds.Release(ref _stretchConstraints);
            ClothGpuIds.Release(ref _bendConstraints);
            ClothGpuIds.Release(ref _positions);
            ClothGpuIds.Release(ref _velocities);
            ClothGpuIds.Release(ref _previousTargets);
            ClothGpuIds.Release(ref _substepTargets);
            ClothGpuIds.Release(ref _substepStarts);
            ClothGpuIds.Release(ref _shapeLambdas);
            ClothGpuIds.Release(ref _stretchLambdas);
            ClothGpuIds.Release(ref _bendLambdas);
            _selfCollision?.Dispose();
            _selfCollision = null;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ClothGpuSolver));
            }
        }
    }
}

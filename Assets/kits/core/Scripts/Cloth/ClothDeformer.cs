using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class ClothDeformer : MonoBehaviour
    {
        public const string LogTag = "[Cloth]";
        public const ClothSolverKind DefaultSolverKind = ClothSolverKind.GpuAsync;

        private const int SkinBatchSize = 64;

        [SerializeField, Tooltip("揺らす部位と焼いた結果を持つ設定")]
        private ClothSetting _setting;

        [SerializeField, Tooltip("計算方式。GPU を選んでも Compute Shader が使えない環境では CPU で解く")]
        private ClothSolverKind _solverKind = DefaultSolverKind;

        [SerializeField, Tooltip("GPU で解くときの Compute Shader。空の欄は Resources の既定を使う")]
        private ClothGpuShaders _gpuShaders = new ClothGpuShaders();

        [SerializeField, Tooltip("ClothCollider を探すキャラクターの根。空の欄は親の Animator、無ければ一番上の親から探す")]
        private Transform _characterRoot;

        private readonly HashSet<string> _warnings = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<PartRuntime> _parts = new List<PartRuntime>();

        private SkinnedMeshRenderer _source;
        private bool _sourceHidden;
        private bool _sourceForcedOff;
        private GameObject _substitute;
        private MeshRenderer _substituteRenderer;
        private Mesh _mesh;
        private Transform[] _bones;
        private Matrix4x4[] _bindposes;
        private bool _hasNormals;
        private bool _hasTangents;
        private float _boundsPadding;
        private bool _gpuStepped;

        private NativeArray<float4x4> _worldSkin;
        private NativeArray<float4x4> _localSkin;
        private NativeArray<int> _weightStarts;
        private NativeArray<byte> _weightCounts;
        private NativeArray<BoneWeight1> _weights;
        private NativeArray<float3> _bindPositions;
        private NativeArray<float3> _bindNormals;
        private NativeArray<float4> _bindTangents;
        private NativeArray<float3> _positions;
        private NativeArray<float3> _normals;
        private NativeArray<float4> _tangents;
        private NativeArray<int> _clothTriangles;
        private NativeArray<int> _normalGroups;
        private NativeArray<int> _clothVertices;
        private NativeArray<float3> _groupSums;
        private NativeArray<float3> _contactRestPositions;
        private NativeArray<float3> _contactPositions;

        private BlendShape[] _blendShapes = Array.Empty<BlendShape>();
        private float[] _appliedBlendWeights = Array.Empty<float>();
        private Vector3[] _workVertices;
        private Vector3[] _workNormals;
        private Vector4[] _workTangents;
        private Vector3[] _restVertices;
        private Vector3[] _restNormals;
        private Vector4[] _restTangents;

        public ClothSetting Setting
        {
            get => _setting;
            set
            {
                _setting = value;
                if (IsSimulating || (Application.isPlaying && isActiveAndEnabled))
                {
                    Activate();
                }
            }
        }

        public ClothSolverKind SolverKind
        {
            get => _solverKind;
            set
            {
                if (!Enum.IsDefined(typeof(ClothSolverKind), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(SolverKind), value, "is not a solver kind");
                }

                _solverKind = value;
                if (IsSimulating || (Application.isPlaying && isActiveAndEnabled))
                {
                    Activate();
                }
            }
        }

        public ClothGpuShaders GpuShaders
        {
            get => _gpuShaders ??= new ClothGpuShaders();
            set
            {
                _gpuShaders = value ?? new ClothGpuShaders();
                if (IsSimulating || (Application.isPlaying && isActiveAndEnabled))
                {
                    Activate();
                }
            }
        }

        public Transform CharacterRoot
        {
            get => _characterRoot;
            set
            {
                _characterRoot = value;
                RefreshColliders();
            }
        }

        // 揺らしている間は元の Renderer を forceRenderingOff で隠すので、元の Renderer の値では隠したいかを書けない。隠すときはここに書く。
        public bool ForceRenderingOff
        {
            get => IsSimulating ? _sourceForcedOff : GetComponent<SkinnedMeshRenderer>().forceRenderingOff;
            set
            {
                if (IsSimulating)
                {
                    _sourceForcedOff = value;
                    SyncRenderer();
                }
                else
                {
                    GetComponent<SkinnedMeshRenderer>().forceRenderingOff = value;
                }
            }
        }

        public bool IsSimulating { get; private set; }

        // SolverKind に GPU を選んでも、使えない環境では CPU に戻るので、実際に解いている方式はこちらで見る。
        public ClothSolverKind ActiveSolverKind { get; private set; } = ClothSolverKind.Cpu;

        public int ParticleCount
        {
            get
            {
                var count = 0;
                foreach (var part in _parts)
                {
                    count += part.Cooked.ParticleCount;
                }

                return count;
            }
        }

        // 軽量モードや焼き直す前の部位は、自己衝突を有効にしていても解かないので、設定ではなく動いているソルバーに聞く。
        public bool SolvesSelfCollision(string partId)
        {
            if (partId == null)
            {
                throw new ArgumentNullException(nameof(partId));
            }

            foreach (var part in _parts)
            {
                if (string.Equals(part.Part.Id, partId, StringComparison.Ordinal))
                {
                    return part.SolvesSelfCollision;
                }
            }

            return false;
        }

        // GPU で解くときは布の頂点を頂点バッファにだけ書くので、このメッシュの vertices には骨に付いた位置が残る。
        public Mesh DeformedMesh => IsSimulating ? _mesh : null;

        public MeshRenderer ClothRenderer => IsSimulating ? _substituteRenderer : null;

        private void OnEnable()
        {
            Activate();
        }

        private void OnDisable()
        {
            Deactivate();
        }

        private void OnDestroy()
        {
            Deactivate();
        }

        private void LateUpdate()
        {
            if (IsSimulating)
            {
                Advance(Time.deltaTime);
            }
        }

        public bool Activate()
        {
            Deactivate();
            _source = GetComponent<SkinnedMeshRenderer>();
            var problem = FindProblem();
            if (problem != null)
            {
                WarnOnce(problem);
                return false;
            }

            var kind = _solverKind;
            if (kind != ClothSolverKind.Cpu)
            {
                var availability = ClothGpuSolver.CheckAvailability(GpuShaders);
                if (availability != ClothGpuAvailability.Available)
                {
                    WarnOnce($"'{name}' asked for the {kind} cloth solver but the GPU cloth is unavailable here ({availability}); using the CPU solver");
                    kind = ClothSolverKind.Cpu;
                }
            }

            var error = TryBuild(kind);
            if (error != null && kind != ClothSolverKind.Cpu)
            {
                // メッシュの頂点の形式などで GPU に書けない布も、揺れを止めずに CPU で解く。
                WarnOnce($"'{name}' could not run the cloth on the GPU and uses the CPU solver: {error}");
                kind = ClothSolverKind.Cpu;
                error = TryBuild(kind);
            }

            if (error != null)
            {
                WarnOnce($"'{name}' could not start the cloth and draws the skinned mesh as it is: {error}");
                return false;
            }

            ActiveSolverKind = kind;
            IsSimulating = true;
            RefreshColliders();
            return true;
        }

        public void Deactivate()
        {
            IsSimulating = false;
            ActiveSolverKind = ClothSolverKind.Cpu;
            _gpuStepped = false;
            foreach (var part in _parts)
            {
                part.Dispose();
            }

            _parts.Clear();
            if (_sourceHidden && _source != null)
            {
                // 次の SyncRenderer の前に止めても、書かれた false を取りこぼさないため。
                if (!_source.forceRenderingOff)
                {
                    _sourceForcedOff = false;
                }

                _source.forceRenderingOff = _sourceForcedOff;
            }

            _sourceHidden = false;

            DestroyCreated(_substitute);
            DestroyCreated(_mesh);
            _substitute = null;
            _substituteRenderer = null;
            _mesh = null;
            _bones = null;
            _bindposes = null;
            _blendShapes = Array.Empty<BlendShape>();
            _appliedBlendWeights = Array.Empty<float>();
            _workVertices = null;
            _workNormals = null;
            _workTangents = null;
            _restVertices = null;
            _restNormals = null;
            _restTangents = null;
            DisposeIfCreated(ref _worldSkin);
            DisposeIfCreated(ref _localSkin);
            DisposeIfCreated(ref _weightStarts);
            DisposeIfCreated(ref _weightCounts);
            DisposeIfCreated(ref _weights);
            DisposeIfCreated(ref _bindPositions);
            DisposeIfCreated(ref _bindNormals);
            DisposeIfCreated(ref _bindTangents);
            DisposeIfCreated(ref _positions);
            DisposeIfCreated(ref _normals);
            DisposeIfCreated(ref _tangents);
            DisposeIfCreated(ref _clothTriangles);
            DisposeIfCreated(ref _normalGroups);
            DisposeIfCreated(ref _clothVertices);
            DisposeIfCreated(ref _groupSums);
            DisposeIfCreated(ref _contactRestPositions);
            DisposeIfCreated(ref _contactPositions);
        }

        // ClothCollider はキャラクターに後から付けられることもあるので、付けた側から呼び直せるようにする。
        public void RefreshColliders()
        {
            if (!IsSimulating)
            {
                return;
            }

            var found = new List<ClothCollider>();
            ClothCollider.CollectUnder(_characterRoot != null ? _characterRoot : ClothCollider.CharacterRootOf(transform), found);
            foreach (var part in _parts)
            {
                part.Colliders.Clear();
                foreach (var id in part.Part.Collision.ColliderIds)
                {
                    var matched = false;
                    foreach (var collider in found)
                    {
                        if (collider.Id == id)
                        {
                            part.Colliders.Add(collider);
                            matched = true;
                        }
                    }

                    if (!matched)
                    {
                        WarnOnce($"'{name}' part '{part.Part.Id}' uses collider '{id}' but no ClothCollider in its character has that id");
                    }
                }

                part.EnsureColliderCapacity(part.Colliders.Count);
            }
        }

        public void Advance(float deltaTime)
        {
            if (!IsSimulating)
            {
                return;
            }

            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "must be finite and not negative");
            }

            if (!TryReadBones())
            {
                FallBack($"'{name}' lost a bone of its skinned mesh and draws it without the cloth");
                return;
            }

            ApplyBlendShapes();
            float4x4 localToWorld = transform.localToWorldMatrix;
            var canStep = math.abs(math.determinant(localToWorld)) > float.Epsilon;
            if (ActiveSolverKind == ClothSolverKind.Cpu)
            {
                AdvanceOnCpu(deltaTime, localToWorld, canStep);
            }
            else
            {
                AdvanceOnGpu(deltaTime, localToWorld, canStep);
            }

            if (IsSimulating)
            {
                SyncRenderer();
            }
        }

        private void AdvanceOnCpu(float deltaTime, float4x4 localToWorld, bool canStep)
        {
            SkinOnCpu();
            var worldToLocal = canStep ? math.inverse(localToWorld) : float4x4.identity;
            if (_contactPositions.IsCreated)
            {
                foreach (var part in _parts)
                {
                    part.WriteContactPositions(_contactPositions);
                }
            }

            foreach (var part in _parts)
            {
                // 拡大率 0 の間は布をメッシュの空間へ戻せないので、骨に付いたまま描いて次のフレームを待つ。
                if (!canStep || !part.Step(deltaTime, localToWorld, _worldSkin, _contactPositions))
                {
                    continue;
                }

                // 後に解く部位がこの部位の今のフレームの位置に当たるよう、解き終えた位置で置き換える。
                part.WriteContactPositions(_contactPositions);

                new ClothBindJob
                {
                    Particles = part.Simulated,
                    BoundVertices = part.BoundVertices,
                    Bindings = part.Bindings,
                    WorldToLocal = worldToLocal,
                    Positions = _positions,
                }.Run();
            }

            if (_hasNormals)
            {
                new ClothNormalJob
                {
                    Positions = _positions,
                    Triangles = _clothTriangles,
                    NormalGroups = _normalGroups,
                    ClothVertices = _clothVertices,
                    HasTangents = _hasTangents,
                    GroupSums = _groupSums,
                    Normals = _normals,
                    Tangents = _tangents,
                }.Run();
            }

            UploadMesh();
        }

        // 布の頂点は GPU が頂点バッファへ直に書くので、CPU では布の外の頂点と接線のために骨で動かした形を先に送り、その上に GPU が書く。
        private void AdvanceOnGpu(float deltaTime, float4x4 localToWorld, bool canStep)
        {
            // 時間が進まない間と拡大率 0 の間は、GPU が書かないので頂点バッファを前のフレームのまま描く。CPU の形を送ると布が骨の形へ跳ぶ。
            if (!canStep || (deltaTime == 0f && _gpuStepped))
            {
                return;
            }

            foreach (var part in _parts)
            {
                // 共有の scheduler はアプリの終わりに捨てられ、捨てた後に積むと例外になるので、布を止めて元のメッシュで描く。
                if (part.SchedulerDisposed)
                {
                    FallBack($"'{name}' lost its GPU cloth scheduler and draws the skinned mesh without the cloth");
                    return;
                }

                // 前のフレームの計算がまだ頂点バッファに書いている間に、CPU の形で上書きしないよう待つ。
                part.SettleGpu();
            }

            SkinOnCpu();
            if (_contactPositions.IsCreated)
            {
                foreach (var part in _parts)
                {
                    part.WriteContactPositions(_contactPositions);
                }
            }

            UploadMesh();

            // メッシュの変更は描画のときまで送られないので、GPU が書く前にここで送り、後から上書きされないようにする。
            _mesh.UploadMeshData(false);

            foreach (var part in _parts)
            {
                if (part.Step(deltaTime, localToWorld, _worldSkin, _contactPositions))
                {
                    part.WriteContactPositions(_contactPositions);
                }
            }

            _gpuStepped = true;
        }

        private void SkinOnCpu()
        {
            var skinning = new ClothSkinJob
            {
                SkinMatrices = _localSkin,
                WeightStarts = _weightStarts,
                WeightCounts = _weightCounts,
                Weights = _weights,
                BindPositions = _bindPositions,
                BindNormals = _bindNormals,
                BindTangents = _bindTangents,
                SkinNormals = _hasNormals,
                SkinTangents = _hasTangents,
                Positions = _positions,
                Normals = _normals,
                Tangents = _tangents,
            }.Schedule(_positions.Length, SkinBatchSize);
            var handles = new NativeArray<JobHandle>(_parts.Count + 1, Allocator.Temp);
            handles[0] = skinning;
            for (var i = 0; i < _parts.Count; i++)
            {
                // GPU の部位は目標位置を GPU で骨から出すので、ほかの部位に当てる位置が要るときだけ CPU でも出す。
                if (_parts[i].NeedsCpuTargets)
                {
                    handles[i + 1] = _parts[i].ScheduleTargets(_worldSkin);
                }
            }

            JobHandle.CompleteAll(handles);
            handles.Dispose();
        }

        private void UploadMesh()
        {
            _mesh.SetVertices(_positions);
            if (_hasNormals)
            {
                _mesh.SetNormals(_normals);
            }

            if (_hasTangents)
            {
                _mesh.SetTangents(_tangents);
            }
        }

        private string TryBuild(ClothSolverKind kind)
        {
            try
            {
                Build(kind);
                return null;
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException)
            {
                Deactivate();
                return e.Message;
            }
        }

        private string FindProblem()
        {
            if (_setting == null)
            {
                return $"'{name}' has no cloth setting and draws the skinned mesh as it is";
            }

            var mesh = _source.sharedMesh;
            if (mesh == null)
            {
                return $"'{name}' has no mesh on its skinned mesh renderer";
            }

            if (!mesh.isReadable)
            {
                return $"mesh '{mesh.name}' on '{name}' is not readable; turn on Read/Write to let the cloth move it";
            }

            if (_setting.Parts.Count == 0)
            {
                return $"cloth setting '{_setting.name}' has no part to move";
            }

            foreach (var part in _setting.Parts)
            {
                var cooked = part == null ? null : _setting.FindCooked(part.Id);
                if (cooked == null || cooked.ParticleCount == 0)
                {
                    return $"cloth setting '{_setting.name}' is not cooked for part '{part?.Id}'; cook it to move the cloth";
                }

                if (!cooked.IsCookedFor(mesh.vertexCount))
                {
                    return $"cloth setting '{_setting.name}' part '{part.Id}' was cooked for {cooked.SourceVertexCount} vertices but mesh '{mesh.name}' on '{name}' has {mesh.vertexCount}";
                }
            }

            var bones = _source.bones;
            var bindposeCount = mesh.bindposeCount;
            if (bindposeCount == 0 || bones.Length < bindposeCount)
            {
                return $"'{name}' has {bones.Length} bones for the {bindposeCount} bind poses of mesh '{mesh.name}'";
            }

            for (var i = 0; i < bindposeCount; i++)
            {
                if (bones[i] == null)
                {
                    return $"'{name}' is missing bone {i} of mesh '{mesh.name}'";
                }
            }

            return null;
        }

        private void Build(ClothSolverKind kind)
        {
            _setting.Validate();
            var source = _source.sharedMesh;

            // GPU の部位は作るときにこのメッシュの頂点バッファを掴むので、部位より先に作る。
            _mesh = Instantiate(source);
            _mesh.hideFlags = HideFlags.HideAndDontSave;
            // MeshRenderer はブレンドシェイプを描かないので、写しからは外し、元の Renderer の重みを骨で動かす前の形に CPU で足す。
            _mesh.ClearBlendShapes();
            _mesh.MarkDynamic();

            _bones = _source.bones;
            _bindposes = source.bindposes;
            var boneCount = _bindposes.Length;
            var vertexCount = source.vertexCount;

            _worldSkin = new NativeArray<float4x4>(boneCount, Allocator.Persistent);
            _localSkin = new NativeArray<float4x4>(boneCount, Allocator.Persistent);
            ReadMeshWeights(source, boneCount);

            _hasNormals = source.HasVertexAttribute(VertexAttribute.Normal);
            _hasTangents = _hasNormals && source.HasVertexAttribute(VertexAttribute.Tangent);
            _bindPositions = ToNative(source.vertices);
            _bindNormals = _hasNormals ? ToNative(source.normals) : new NativeArray<float3>(0, Allocator.Persistent);
            _bindTangents = _hasTangents ? ToNative(source.tangents) : new NativeArray<float4>(0, Allocator.Persistent);
            _positions = new NativeArray<float3>(vertexCount, Allocator.Persistent);
            _normals = new NativeArray<float3>(_hasNormals ? vertexCount : 0, Allocator.Persistent);
            _tangents = new NativeArray<float4>(_hasTangents ? vertexCount : 0, Allocator.Persistent);
            ReadBlendShapes(source);

            var normalGroups = new int[vertexCount];
            for (var i = 0; i < normalGroups.Length; i++)
            {
                normalGroups[i] = -1;
            }

            var groupOfParticle = new Dictionary<long, int>();
            var groupCount = 0;
            _boundsPadding = 0f;
            for (var p = 0; p < _setting.Parts.Count; p++)
            {
                var part = _setting.Parts[p];
                var cooked = _setting.FindCooked(part.Id);
                var runtime = new PartRuntime(part, cooked, CreateSolver(part, kind), boneCount, _mesh);
                _parts.Add(runtime);
                _boundsPadding = Mathf.Max(_boundsPadding, part.Motion.MaxDistance);
                for (var i = 0; i < cooked.BoundVertices.Count; i++)
                {
                    var binding = cooked.VertexBindings[i];
                    if (binding.ParticleA == binding.ParticleB && binding.ParticleA == binding.ParticleC)
                    {
                        var key = ((long)p << 32) | (uint)binding.ParticleA;
                        if (!groupOfParticle.TryGetValue(key, out var group))
                        {
                            group = groupCount++;
                            groupOfParticle.Add(key, group);
                        }

                        normalGroups[cooked.BoundVertices[i]] = group;
                    }
                    else
                    {
                        normalGroups[cooked.BoundVertices[i]] = groupCount++;
                    }
                }
            }

            var clothVertices = new List<int>();
            for (var v = 0; v < normalGroups.Length; v++)
            {
                if (normalGroups[v] >= 0)
                {
                    clothVertices.Add(v);
                }
            }

            ConnectOtherCloths();

            _normalGroups = new NativeArray<int>(normalGroups, Allocator.Persistent);
            _clothVertices = new NativeArray<int>(clothVertices.ToArray(), Allocator.Persistent);
            _groupSums = new NativeArray<float3>(groupCount, Allocator.Persistent);
            _clothTriangles = new NativeArray<int>(ClothTriangles(source, normalGroups), Allocator.Persistent);

            _substitute = new GameObject(nameof(ClothDeformer)) { hideFlags = HideFlags.HideAndDontSave };
            _substitute.transform.SetParent(transform, false);
            _substitute.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _substituteRenderer = _substitute.AddComponent<MeshRenderer>();
            _sourceForcedOff = _source.forceRenderingOff;
            _source.forceRenderingOff = true;
            _sourceHidden = true;
            SyncRenderer();
        }

        private void ReadBlendShapes(Mesh source)
        {
            var shapeCount = source.blendShapeCount;
            if (shapeCount == 0)
            {
                return;
            }

            var vertexCount = source.vertexCount;
            _restVertices = source.vertices;
            _restNormals = _hasNormals ? source.normals : null;
            _restTangents = _hasTangents ? source.tangents : null;
            _workVertices = new Vector3[vertexCount];
            _workNormals = _hasNormals ? new Vector3[vertexCount] : null;
            _workTangents = _hasTangents ? new Vector4[vertexCount] : null;
            _blendShapes = new BlendShape[shapeCount];
            _appliedBlendWeights = new float[shapeCount];
            var denseVertices = new Vector3[vertexCount];
            var denseNormals = new Vector3[vertexCount];
            var denseTangents = new Vector3[vertexCount];
            for (var shape = 0; shape < shapeCount; shape++)
            {
                var frameCount = source.GetBlendShapeFrameCount(shape);
                var blend = new BlendShape(frameCount);
                for (var frame = 0; frame < frameCount; frame++)
                {
                    blend.Weights[frame] = source.GetBlendShapeFrameWeight(shape, frame);
                    source.GetBlendShapeFrameVertices(shape, frame, denseVertices, denseNormals, denseTangents);
                    var count = 0;
                    for (var v = 0; v < vertexCount; v++)
                    {
                        if (denseVertices[v] != Vector3.zero || denseNormals[v] != Vector3.zero || denseTangents[v] != Vector3.zero)
                        {
                            count++;
                        }
                    }

                    var indices = new int[count];
                    var vertices = new Vector3[count];
                    var normals = new Vector3[count];
                    var tangents = new Vector3[count];
                    var at = 0;
                    for (var v = 0; v < vertexCount; v++)
                    {
                        if (denseVertices[v] == Vector3.zero && denseNormals[v] == Vector3.zero && denseTangents[v] == Vector3.zero)
                        {
                            continue;
                        }

                        indices[at] = v;
                        vertices[at] = denseVertices[v];
                        normals[at] = denseNormals[v];
                        tangents[at] = denseTangents[v];
                        at++;
                    }

                    blend.Indices[frame] = indices;
                    blend.Vertices[frame] = vertices;
                    blend.Normals[frame] = normals;
                    blend.Tangents[frame] = tangents;
                }

                _blendShapes[shape] = blend;
            }
        }

        // 重みが変わらない間は前の形を使い回し、表情を動かしていないキャラクターに毎フレーム頂点を足し直させない。
        private void ApplyBlendShapes()
        {
            if (_blendShapes.Length == 0)
            {
                return;
            }

            var changed = false;
            for (var shape = 0; shape < _blendShapes.Length; shape++)
            {
                var weight = _source.GetBlendShapeWeight(shape);
                if (weight != _appliedBlendWeights[shape])
                {
                    _appliedBlendWeights[shape] = weight;
                    changed = true;
                }
            }

            if (!changed)
            {
                return;
            }

            var vertices = _workVertices;
            var normals = _hasNormals ? _workNormals : null;
            var tangents = _hasTangents ? _workTangents : null;
            Array.Copy(_restVertices, vertices, vertices.Length);
            if (normals != null)
            {
                Array.Copy(_restNormals, normals, normals.Length);
            }

            if (tangents != null)
            {
                Array.Copy(_restTangents, tangents, tangents.Length);
            }

            for (var shape = 0; shape < _blendShapes.Length; shape++)
            {
                var weight = _appliedBlendWeights[shape];
                if (weight == 0f)
                {
                    continue;
                }

                var blend = _blendShapes[shape];
                blend.Blend(weight, out var lower, out var lowerAmount, out var upper, out var upperAmount);
                blend.AddFrame(lower, lowerAmount, vertices, normals, tangents);
                if (upper >= 0)
                {
                    blend.AddFrame(upper, upperAmount, vertices, normals, tangents);
                }
            }

            for (var v = 0; v < vertices.Length; v++)
            {
                _bindPositions[v] = vertices[v];
            }

            if (_hasNormals)
            {
                for (var v = 0; v < normals.Length; v++)
                {
                    _bindNormals[v] = normals[v];
                }
            }

            if (_hasTangents)
            {
                for (var v = 0; v < tangents.Length; v++)
                {
                    _bindTangents[v] = tangents[v];
                }
            }
        }

        // 部位ごとに別のソルバーで解くので、自己衝突を解く部位の粒子を 1 つの配列に並べ、各部位にはほかの部位の三角形だけを渡す。
        private void ConnectOtherCloths()
        {
            var colliding = new List<PartRuntime>();
            foreach (var part in _parts)
            {
                if (part.Part.Collision.SelfCollision && !part.Part.Lightweight && part.Cooked.TriangleCount == 0)
                {
                    WarnOnce($"cloth setting '{_setting.name}' part '{part.Part.Id}' was cooked without triangles and does not collide with itself; cook it again");
                }

                if (part.SolvesSelfCollision)
                {
                    colliding.Add(part);
                }
            }

            if (colliding.Count < 2)
            {
                return;
            }

            var total = 0;
            foreach (var part in colliding)
            {
                part.ContactOffset = total;
                total += part.Cooked.ParticleCount;
            }

            _contactRestPositions = new NativeArray<float3>(total, Allocator.Persistent);
            _contactPositions = new NativeArray<float3>(total, Allocator.Persistent);
            foreach (var part in colliding)
            {
                for (var i = 0; i < part.Cooked.ParticleCount; i++)
                {
                    _contactRestPositions[part.ContactOffset + i] = part.Cooked.ParticlePositions[i];
                }
            }

            foreach (var part in colliding)
            {
                var triangles = new List<int3>();
                foreach (var other in colliding)
                {
                    if (other == part)
                    {
                        continue;
                    }

                    var indices = other.Cooked.ParticleTriangles;
                    for (var t = 0; t < indices.Count; t += 3)
                    {
                        triangles.Add(new int3(indices[t], indices[t + 1], indices[t + 2]) + other.ContactOffset);
                    }
                }

                using var otherTriangles = new NativeArray<int3>(triangles.ToArray(), Allocator.Temp);
                part.SetOtherCloths(_contactRestPositions, otherTriangles);
            }
        }

        private IClothSolver CreateSolver(ClothPart part, ClothSolverKind kind)
        {
            if (kind == ClothSolverKind.Cpu)
            {
                return new ClothCpuSolver(part);
            }

            // GpuAsync は布をまとめて流すため共有の scheduler に積み、Gpu はその場で描画のキューに流す。
            var scheduler = kind == ClothSolverKind.GpuAsync ? ClothGpuScheduler.Shared : null;
            if (!ClothGpuSolver.TryCreate(part, GpuShaders, scheduler, out var solver, out var availability))
            {
                throw new InvalidOperationException($"the GPU cloth is unavailable here ({availability})");
            }

            return solver;
        }

        private void ReadMeshWeights(Mesh mesh, int boneCount)
        {
            // この 2 つの配列はメッシュが持っていて、メッシュを書き換えると消えるので、手放さずに写しを取る。
            var weights = mesh.GetAllBoneWeights();
            var counts = mesh.GetBonesPerVertex();
            if (counts.Length != mesh.vertexCount)
            {
                throw new InvalidOperationException($"mesh '{mesh.name}' has no bone weights; the cloth needs a skinned mesh");
            }

            _weights = new NativeArray<BoneWeight1>(weights, Allocator.Persistent);
            _weightCounts = new NativeArray<byte>(counts, Allocator.Persistent);

            _weightStarts = new NativeArray<int>(_weightCounts.Length, Allocator.Persistent);
            var start = 0;
            for (var v = 0; v < _weightCounts.Length; v++)
            {
                _weightStarts[v] = start;
                start += _weightCounts[v];
            }

            for (var i = 0; i < _weights.Length; i++)
            {
                CheckBoneIndex(_weights[i].boneIndex, boneCount, mesh.name);
            }
        }

        private bool TryReadBones()
        {
            var worldToLocal = transform.worldToLocalMatrix;
            for (var i = 0; i < _bindposes.Length; i++)
            {
                var bone = _bones[i];
                if (bone == null)
                {
                    return false;
                }

                var world = bone.localToWorldMatrix * _bindposes[i];
                _worldSkin[i] = world;
                _localSkin[i] = worldToLocal * world;
            }

            return true;
        }

        private void SyncRenderer()
        {
            var target = _substituteRenderer;
            _source.GetSharedMaterials(_materials);
            target.SetSharedMaterials(_materials);
            target.enabled = _source.enabled;
            // 隠している間に元の Renderer へ false を書かれたら、見せたいと受け取って隠し直す。true は隠している値と見分けられないので ForceRenderingOff で受ける。
            if (!_source.forceRenderingOff)
            {
                _sourceForcedOff = false;
                _source.forceRenderingOff = true;
            }

            target.forceRenderingOff = _sourceForcedOff;
            target.shadowCastingMode = _source.shadowCastingMode;
            target.receiveShadows = _source.receiveShadows;
            target.lightProbeUsage = _source.lightProbeUsage;
            target.reflectionProbeUsage = _source.reflectionProbeUsage;
            target.probeAnchor = _source.probeAnchor;
            target.motionVectorGenerationMode = _source.motionVectorGenerationMode;
            target.allowOcclusionWhenDynamic = _source.allowOcclusionWhenDynamic;
            target.renderingLayerMask = _source.renderingLayerMask;
            target.rendererPriority = _source.rendererPriority;
            target.sortingLayerID = _source.sortingLayerID;
            target.sortingOrder = _source.sortingOrder;
            _substitute.layer = gameObject.layer;
            target.bounds = SourceBounds();
        }

        // 元の SkinnedMeshRenderer のバウンズを引き継ぎ、布が骨から離れられる分だけ広げて、揺れた裾が画面の端で消えないようにする。
        private Bounds SourceBounds()
        {
            var local = _source.localBounds;
            var space = _source.rootBone != null ? _source.rootBone : _source.transform;
            var matrix = space.localToWorldMatrix;
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (var corner = 0; corner < 8; corner++)
            {
                var offset = new Vector3(
                    (corner & 1) == 0 ? -local.extents.x : local.extents.x,
                    (corner & 2) == 0 ? -local.extents.y : local.extents.y,
                    (corner & 4) == 0 ? -local.extents.z : local.extents.z);
                var point = matrix.MultiplyPoint3x4(local.center + offset);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            var bounds = new Bounds();
            bounds.SetMinMax(min, max);
            bounds.Expand(_boundsPadding * 2f);
            return bounds;
        }

        private void FallBack(string reason)
        {
            Deactivate();
            WarnOnce(reason);
        }

        private void WarnOnce(string message)
        {
            if (_warnings.Add(message))
            {
                Debug.LogWarning($"{LogTag} {message}", this);
            }
        }

        private static int[] ClothTriangles(Mesh mesh, int[] normalGroups)
        {
            var result = new List<int>();
            for (var subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                if (mesh.GetTopology(subMesh) != MeshTopology.Triangles)
                {
                    continue;
                }

                var triangles = mesh.GetTriangles(subMesh);
                for (var t = 0; t < triangles.Length; t += 3)
                {
                    if (normalGroups[triangles[t]] >= 0 || normalGroups[triangles[t + 1]] >= 0 || normalGroups[triangles[t + 2]] >= 0)
                    {
                        result.Add(triangles[t]);
                        result.Add(triangles[t + 1]);
                        result.Add(triangles[t + 2]);
                    }
                }
            }

            return result.ToArray();
        }

        private static void CheckBoneIndex(int boneIndex, int boneCount, string meshName)
        {
            if (boneIndex < 0 || boneIndex >= boneCount)
            {
                throw new InvalidOperationException($"mesh '{meshName}' points at bone {boneIndex} of {boneCount}");
            }
        }

        private static NativeArray<float3> ToNative(Vector3[] source)
        {
            var array = new NativeArray<float3>(source.Length, Allocator.Persistent);
            for (var i = 0; i < source.Length; i++)
            {
                array[i] = source[i];
            }

            return array;
        }

        private static NativeArray<float4> ToNative(Vector4[] source)
        {
            var array = new NativeArray<float4>(source.Length, Allocator.Persistent);
            for (var i = 0; i < source.Length; i++)
            {
                array[i] = source[i];
            }

            return array;
        }

        private static void DestroyCreated(Object created)
        {
            if (created == null)
            {
                return;
            }

            // 編集中やテストでは Destroy が効かないので、その場で消す。
            if (Application.isPlaying)
            {
                Destroy(created);
            }
            else
            {
                DestroyImmediate(created);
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

        private sealed class BlendShape
        {
            public BlendShape(int frameCount)
            {
                Weights = new float[frameCount];
                Indices = new int[frameCount][];
                Vertices = new Vector3[frameCount][];
                Normals = new Vector3[frameCount][];
                Tangents = new Vector3[frameCount][];
            }

            public float[] Weights { get; }

            // 差分が 0 でない頂点だけを持つので、Indices と Vertices・Normals・Tangents は同じ並びの添字で対応する。
            public int[][] Indices { get; }

            public Vector3[][] Vertices { get; }

            public Vector3[][] Normals { get; }

            public Vector3[][] Tangents { get; }

            // SkinnedMeshRenderer と同じく、最初のフレームまでは 0 から伸ばし、その先は前後のフレームの間を取る。
            public void Blend(float weight, out int lower, out float lowerAmount, out int upper, out float upperAmount)
            {
                var last = Weights.Length - 1;
                if (last == 0 || weight <= Weights[0])
                {
                    lower = 0;
                    lowerAmount = Weights[0] != 0f ? weight / Weights[0] : 0f;
                    upper = -1;
                    upperAmount = 0f;
                    return;
                }

                var frame = 0;
                while (frame < last - 1 && weight > Weights[frame + 1])
                {
                    frame++;
                }

                var span = Weights[frame + 1] - Weights[frame];
                var t = span > 0f ? (weight - Weights[frame]) / span : 1f;
                lower = frame;
                lowerAmount = 1f - t;
                upper = frame + 1;
                upperAmount = t;
            }

            public void AddFrame(int frame, float amount, Vector3[] vertices, Vector3[] normals, Vector4[] tangents)
            {
                if (amount == 0f)
                {
                    return;
                }

                var indices = Indices[frame];
                var deltaVertices = Vertices[frame];
                var deltaNormals = Normals[frame];
                var deltaTangents = Tangents[frame];
                for (var i = 0; i < indices.Length; i++)
                {
                    var v = indices[i];
                    vertices[v] += deltaVertices[i] * amount;
                    if (normals != null)
                    {
                        normals[v] += deltaNormals[i] * amount;
                    }

                    if (tangents != null)
                    {
                        var delta = deltaTangents[i] * amount;
                        tangents[v] += new Vector4(delta.x, delta.y, delta.z, 0f);
                    }
                }
            }
        }

        private sealed class PartRuntime : IDisposable
        {
            private readonly IClothSolver _solver;
            private NativeArray<int> _weightStarts;
            private NativeArray<byte> _weightCounts;
            private NativeArray<BoneWeight1> _weights;
            private NativeArray<float3> _bindPositions;
            private NativeArray<float3> _targets;
            private NativeArray<float3> _simulated;
            private NativeArray<int> _boundVertices;
            private NativeArray<ClothVertexBinding> _bindings;
            private NativeArray<ClothColliderShape> _shapes;
            // Job の安全確認は同じ配列を読みと書きの両方に渡すことを許さないので、空の配列も別々に持つ。
            private NativeArray<float3> _noBindNormals;
            private NativeArray<float4> _noBindTangents;
            private NativeArray<float3> _noNormals;
            private NativeArray<float4> _noTangents;

            private bool _hasSimulated;

            public PartRuntime(ClothPart part, ClothCookedData cooked, IClothSolver solver, int boneCount, Mesh mesh)
            {
                Part = part;
                Cooked = cooked;
                _solver = solver;
                Gpu = solver as ClothGpuSolver;
                try
                {
                    _solver.Initialize(cooked, part.Motion);
                    Allocate(cooked, boneCount);
                    if (Gpu != null)
                    {
                        // GPU は重みが 0 の骨の行列も読むので、メッシュの骨より大きい番号は重みに関わらず断る。
                        if (Gpu.BoneCount > boneCount)
                        {
                            throw new InvalidOperationException($"cooked cloth '{cooked.PartId}' points at bone {Gpu.BoneCount - 1} of {boneCount}");
                        }

                        Gpu.AttachMesh(mesh);
                    }
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public ClothPart Part { get; }

            public ClothCookedData Cooked { get; }

            public ClothGpuSolver Gpu { get; }

            public bool SolvesSelfCollision => _solver.SolvesSelfCollision;

            public int ContactOffset { get; set; } = -1;

            public bool NeedsCpuTargets => Gpu == null || ContactOffset >= 0;

            public bool SchedulerDisposed => Gpu?.Scheduler != null && Gpu.Scheduler.IsDisposed;

            public List<ClothCollider> Colliders { get; } = new List<ClothCollider>();

            public NativeArray<float3> Simulated => _simulated;

            public NativeArray<int> BoundVertices => _boundVertices;

            public NativeArray<ClothVertexBinding> Bindings => _bindings;

            public JobHandle ScheduleTargets(NativeArray<float4x4> worldSkin)
            {
                return new ClothSkinJob
                {
                    SkinMatrices = worldSkin,
                    WeightStarts = _weightStarts,
                    WeightCounts = _weightCounts,
                    Weights = _weights,
                    BindPositions = _bindPositions,
                    BindNormals = _noBindNormals,
                    BindTangents = _noBindTangents,
                    SkinNormals = false,
                    SkinTangents = false,
                    Positions = _targets,
                    Normals = _noNormals,
                    Tangents = _noTangents,
                }.Schedule(_targets.Length, SkinBatchSize);
            }

            public void EnsureColliderCapacity(int count)
            {
                if (_shapes.IsCreated && _shapes.Length >= count)
                {
                    return;
                }

                DisposeIfCreated(ref _shapes);
                _shapes = new NativeArray<ClothColliderShape>(count, Allocator.Persistent);
            }

            public void SetOtherCloths(NativeArray<float3> restPositions, NativeArray<int3> triangles)
            {
                _solver.SetOtherCloths(restPositions, triangles);
            }

            // 最初のフレームはまだ解いた位置が無いので、骨に付いた目標の位置を代わりに置く。
            public void WriteContactPositions(NativeArray<float3> contactPositions)
            {
                if (ContactOffset < 0)
                {
                    return;
                }

                var source = _hasSimulated ? _simulated : _targets;
                NativeArray<float3>.Copy(source, 0, contactPositions, ContactOffset, source.Length);
            }

            public void SettleGpu()
            {
                Gpu?.Scheduler?.Settle(Gpu);
            }

            public bool Step(float deltaTime, float4x4 localToWorld, NativeArray<float4x4> worldSkin, NativeArray<float3> contactPositions)
            {
                if (ContactOffset >= 0)
                {
                    _solver.SetOtherClothPositions(contactPositions);
                }

                var active = 0;
                foreach (var collider in Colliders)
                {
                    // ClothCollider は OnEnable を持たず、編集中は isActiveAndEnabled が立たないので、有効と表示の 2 つを直に見る。
                    if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy)
                    {
                        _shapes[active++] = collider.GetWorldShape();
                    }
                }

                _solver.SetWorldTransform(localToWorld);
                var shapes = _shapes.GetSubArray(0, active);
                if (Gpu != null)
                {
                    Gpu.StepSkinned(deltaTime, worldSkin, shapes);

                    // 読み戻すと非同期の計算を待つことになるので、ほかの部位に当てる位置が要るときだけ読む。
                    if (ContactOffset < 0)
                    {
                        return false;
                    }
                }
                else
                {
                    _solver.Step(deltaTime, _targets, shapes);
                }

                if (!_solver.TryCopyPositions(_simulated))
                {
                    return false;
                }

                _hasSimulated = true;
                return true;
            }

            public void Dispose()
            {
                _solver?.Dispose();
                DisposeIfCreated(ref _weightStarts);
                DisposeIfCreated(ref _weightCounts);
                DisposeIfCreated(ref _weights);
                DisposeIfCreated(ref _bindPositions);
                DisposeIfCreated(ref _targets);
                DisposeIfCreated(ref _simulated);
                DisposeIfCreated(ref _boundVertices);
                DisposeIfCreated(ref _bindings);
                DisposeIfCreated(ref _shapes);
                DisposeIfCreated(ref _noBindNormals);
                DisposeIfCreated(ref _noBindTangents);
                DisposeIfCreated(ref _noNormals);
                DisposeIfCreated(ref _noTangents);
            }

            private void Allocate(ClothCookedData cooked, int boneCount)
            {
                var count = cooked.ParticleCount;
                _weightStarts = new NativeArray<int>(count, Allocator.Persistent);
                _weightCounts = new NativeArray<byte>(count, Allocator.Persistent);
                _weights = new NativeArray<BoneWeight1>(count * 4, Allocator.Persistent);
                _bindPositions = new NativeArray<float3>(count, Allocator.Persistent);
                _targets = new NativeArray<float3>(count, Allocator.Persistent);
                _simulated = new NativeArray<float3>(count, Allocator.Persistent);
                _noBindNormals = new NativeArray<float3>(0, Allocator.Persistent);
                _noBindTangents = new NativeArray<float4>(0, Allocator.Persistent);
                _noNormals = new NativeArray<float3>(0, Allocator.Persistent);
                _noTangents = new NativeArray<float4>(0, Allocator.Persistent);
                _shapes = new NativeArray<ClothColliderShape>(0, Allocator.Persistent);
                var next = 0;
                for (var i = 0; i < count; i++)
                {
                    _bindPositions[i] = cooked.ParticlePositions[i];
                    _weightStarts[i] = next;
                    var skin = cooked.ParticleSkinWeights[i];
                    var added = 0;
                    added += Add(ref next, skin.boneIndex0, skin.weight0, boneCount, cooked.PartId);
                    added += Add(ref next, skin.boneIndex1, skin.weight1, boneCount, cooked.PartId);
                    added += Add(ref next, skin.boneIndex2, skin.weight2, boneCount, cooked.PartId);
                    added += Add(ref next, skin.boneIndex3, skin.weight3, boneCount, cooked.PartId);
                    _weightCounts[i] = (byte)added;
                }

                var bound = cooked.BoundVertices;
                var bindings = cooked.VertexBindings;
                _boundVertices = new NativeArray<int>(bound.Count, Allocator.Persistent);
                _bindings = new NativeArray<ClothVertexBinding>(bindings.Count, Allocator.Persistent);
                for (var i = 0; i < bound.Count; i++)
                {
                    _boundVertices[i] = bound[i];
                    _bindings[i] = bindings[i];
                }
            }

            private int Add(ref int next, int boneIndex, float weight, int boneCount, string partId)
            {
                if (!(weight > 0f))
                {
                    return 0;
                }

                if (boneIndex < 0 || boneIndex >= boneCount)
                {
                    throw new InvalidOperationException($"cooked cloth '{partId}' points at bone {boneIndex} of {boneCount}");
                }

                _weights[next++] = new BoneWeight1 { boneIndex = boneIndex, weight = weight };
                return 1;
            }
        }
    }
}

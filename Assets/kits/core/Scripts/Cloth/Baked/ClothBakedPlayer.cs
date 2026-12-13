using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ClothBakedPlayer : MonoBehaviour
    {
        public const string ShaderResourcePath = "GameKitCloth/ClothBakedPlayback";
        public const string TexelKeywordPrefix = "_CLOTH_TEXEL_UV";
        public const bool DefaultPlayOnEnable = true;
        public const int NoTexelChannel = -1;

        // UV0 は表面の絵が使うので、テクセル座標は 1 番から探す。
        public const int FirstTexelChannel = 1;
        public const int LastTexelChannel = 7;

        public static readonly int PositionsId = Shader.PropertyToID("_ClothPositions");
        public static readonly int FramesId = Shader.PropertyToID("_ClothFrames");
        public static readonly int LayoutId = Shader.PropertyToID("_ClothLayout");
        public static readonly int BoundsMinId = Shader.PropertyToID("_ClothBoundsMin");
        public static readonly int BoundsSizeId = Shader.PropertyToID("_ClothBoundsSize");

        [SerializeField, Tooltip("再生する焼いた布。各フレームの位置テクスチャを持つものを入れる。圧縮した clip で流すときは空にする")]
        private ClothBakedClip _clip;

        [SerializeField, Tooltip("再生する圧縮した焼いた布。生の clip で流すときは空にする")]
        private ClothDctClip _compressedClip;

        [SerializeField, Tooltip("再生の速さとループ")]
        private ClothPlaybackSpec _playback = new ClothPlaybackSpec();

        [SerializeField, Tooltip("描くマテリアル。空なら Resources/" + ShaderResourcePath + " のシェーダーから作る。差し替えるときも同じプロパティとキーワードを読むシェーダーにする")]
        private Material _material;

        [SerializeField, Tooltip("有効になったときに再生を始めるか")]
        private bool _playOnEnable = DefaultPlayOnEnable;

        private readonly HashSet<string> _warnings = new HashSet<string>(StringComparer.Ordinal);

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _previousMesh;
        private Material[] _previousMaterials;
        private Mesh _mesh;
        private Material _playbackMaterial;
        private MaterialPropertyBlock _block;
        private double _playbackTime;

        private ClothVatSource _vat;

        // 流している clip が壊されると Unity の比較では null に見えるので、どちらで流しているかは別に持つ。
        private bool _usesCompressed;
        private ClothDctClip _activeCompressed;
        private RenderTexture _frameTarget;
        private ClothBakedFrame? _writtenFrame;
        private ClothDctPositionSampler _sampler;

        private readonly List<MeshRenderer> _lodRenderers = new List<MeshRenderer>();
        private readonly List<Mesh> _lodMeshes = new List<Mesh>();
        private GameObject _lodRoot;
        private LODGroup _lodGroup;
        private float[] _appliedLodHeights = System.Array.Empty<float>();
        private bool _previousForceRenderingOff;
        private bool _hidesOwnRenderer;

        public ClothBakedClip Clip
        {
            get => _clip;
            set
            {
                _clip = value;
                // 2 つの欄が両方埋まるとどちらを流すか決まらないので、片方を入れたらもう片方を空ける。
                if (value != null)
                {
                    _compressedClip = null;
                }

                Reactivate();
            }
        }

        public ClothDctClip CompressedClip
        {
            get => _compressedClip;
            set
            {
                _compressedClip = value;
                if (value != null)
                {
                    _clip = null;
                }

                Reactivate();
            }
        }

        public ClothPlaybackSpec Playback
        {
            get => _playback ??= new ClothPlaybackSpec();
            set
            {
                var next = value ?? new ClothPlaybackSpec();
                if (IsActive)
                {
                    next.Validate();
                }

                _playback = next;
                if (IsActive)
                {
                    Apply();
                }
            }
        }

        public Material Material
        {
            get => _material;
            set
            {
                _material = value;
                Reactivate();
            }
        }

        public bool PlayOnEnable
        {
            get => _playOnEnable;
            set => _playOnEnable = value;
        }

        public bool IsActive { get; private set; }

        public bool IsPlaying { get; private set; }

        public bool IsCompressed => IsActive && _usesCompressed;

        public ClothBakedFrame CurrentFrame { get; private set; }

        public int TexelChannel { get; private set; } = NoTexelChannel;

        public Mesh PlaybackMesh => IsActive ? _mesh : null;

        public Material PlaybackMaterial => IsActive ? _playbackMaterial : null;

        // 流している clip の LOD の段の数。clip が LOD を持たなければ 0。
        public int LodCount { get; private set; }

        // 段が 2 つ以上あるときに、隠した子に置いて距離で切り替えさせている LODGroup。
        public LODGroup LodGroup => IsActive ? _lodGroup : null;

        // LOD0 から順に、各段を描く隠した子のレンダラー。段が 2 つ以上無ければ空で、自分のレンダラーが LOD0 を描く。
        public IReadOnlyList<MeshRenderer> LodRenderers => _lodRenderers;

        public IClothBakedFrameSource FrameSource => !IsActive ? null : _usesCompressed ? _activeCompressed : (IClothBakedFrameSource)_vat;

        // 生の clip ではシェーダーが全フレームを積んだテクスチャを直に引き、圧縮した clip では展開した今のフレームだけを持つテクスチャを引く。
        public Texture PositionTexture => !IsActive ? null : _usesCompressed ? _frameTarget : (Texture)_vat.PositionTexture;

        // 速さを掛ける前の経過秒。速さとループを ClothBakedTime に任せるため、clip 上の時刻ではなくこちらを持つ。
        public double PlaybackTime
        {
            get => _playbackTime;
            set
            {
                if (!(value >= 0d) || double.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(PlaybackTime), value, "must be finite and not negative");
                }

                _playbackTime = value;
                if (IsActive)
                {
                    Apply();
                }
            }
        }

        private void OnEnable()
        {
            if (Activate() && _playOnEnable)
            {
                Play();
            }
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
            Advance(Time.deltaTime);
        }

        public bool Play()
        {
            if (!IsActive && !Activate())
            {
                return false;
            }

            if (ReachedEnd())
            {
                _playbackTime = 0d;
            }

            IsPlaying = true;
            Apply();
            return IsActive;
        }

        public void Stop()
        {
            IsPlaying = false;
        }

        public void Advance(float deltaTime)
        {
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "must be finite and not negative");
            }

            if (!IsActive)
            {
                return;
            }

            if (IsPlaying)
            {
                _playbackTime += deltaTime;
                var end = EndTime();
                if (end.HasValue && _playbackTime >= end.Value)
                {
                    _playbackTime = end.Value;
                    IsPlaying = false;
                }
            }

            Apply();
        }

        public bool Activate()
        {
            Deactivate();
            var problem = FindProblem(out var timing, out var channel, out var shader);
            if (problem != null)
            {
                WarnOnce(problem);
                return false;
            }

            _filter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _previousMesh = _filter.sharedMesh;
            _previousMaterials = _renderer.sharedMaterials;

            if (_compressedClip != null)
            {
                _usesCompressed = true;
                _activeCompressed = _compressedClip;
                _frameTarget = BuildFrameTarget(timing);
            }
            else
            {
                _vat = new ClothVatSource(_clip);
            }

            var lods = timing.Lods;
            _mesh = BuildMesh(timing, channel, lods.Count > 0 ? lods[0] : null);
            _playbackMaterial = BuildMaterial(_material, shader, channel);
            var materials = new Material[Mathf.Max(1, _mesh.subMeshCount)];
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = _playbackMaterial;
            }

            _filter.sharedMesh = _mesh;
            _renderer.sharedMaterials = materials;
            LodCount = lods.Count;
            if (lods.Count > 1)
            {
                BuildLodGroup(timing, materials);
            }

            _block ??= new MaterialPropertyBlock();
            TexelChannel = channel;
            IsActive = true;
            Apply();
            return IsActive;
        }

        public void Deactivate()
        {
            IsActive = false;
            IsPlaying = false;
            TexelChannel = NoTexelChannel;
            CurrentFrame = default;
            LodCount = 0;

            // 壊される途中では MeshFilter や MeshRenderer が先に消えていることがある。
            if (_filter != null && _filter.sharedMesh == _mesh)
            {
                _filter.sharedMesh = _previousMesh;
            }

            if (_renderer != null)
            {
                if (_previousMaterials != null)
                {
                    _renderer.sharedMaterials = _previousMaterials;
                }

                if (_hidesOwnRenderer)
                {
                    // 次の SyncLodRenderers の前に止めても、書かれた false を取りこぼさないため。
                    if (!_renderer.forceRenderingOff)
                    {
                        _previousForceRenderingOff = false;
                    }

                    _renderer.forceRenderingOff = _previousForceRenderingOff;
                }

                _renderer.SetPropertyBlock(null);
            }

            DestroyOwned(_lodRoot);
            foreach (var lodMesh in _lodMeshes)
            {
                DestroyOwned(lodMesh);
            }

            _hidesOwnRenderer = false;
            _lodRoot = null;
            _lodGroup = null;
            _appliedLodHeights = System.Array.Empty<float>();
            _lodRenderers.Clear();
            _lodMeshes.Clear();

            // clip は書き出し先ごとに展開の途中結果を持つので、作った書き出し先を壊す前に手放させる。
            if (!(_activeCompressed is null) && !(_frameTarget is null))
            {
                _activeCompressed.Release(_frameTarget);
            }

            _vat?.Dispose();
            DestroyOwned(_frameTarget);
            DestroyOwned(_mesh);
            DestroyOwned(_playbackMaterial);
            _vat = null;
            _usesCompressed = false;
            _activeCompressed = null;
            _frameTarget = null;
            _writtenFrame = null;
            _sampler = null;
            _mesh = null;
            _playbackMaterial = null;
            _previousMesh = null;
            _previousMaterials = null;
            _filter = null;
            _renderer = null;
        }

        // 今のフレームの頂点の位置を、元メッシュの頂点の順にメッシュの空間で CPU から読む。描くための位置は GPU にだけあるので、当たりや確かめに使う側のためにある。
        public void ReadPositions(List<Vector3> positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (!IsActive)
            {
                throw new InvalidOperationException($"'{name}' is not playing a baked clip, so it has no positions to read");
            }

            var frame = CurrentFrame;
            if (_usesCompressed)
            {
                _sampler ??= new ClothDctPositionSampler(_activeCompressed);
                _sampler.Read(frame, positions);
                return;
            }

            positions.Clear();
            for (var v = 0; v < _vat.Clip.VertexCount; v++)
            {
                positions.Add(_vat.Position(v, frame));
            }
        }

        public static int FindFreeTexelChannel(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            for (var channel = FirstTexelChannel; channel <= LastTexelChannel; channel++)
            {
                if (!mesh.HasVertexAttribute(TexCoord(channel)))
                {
                    return channel;
                }
            }

            return NoTexelChannel;
        }

        public static string TexelKeyword(int channel)
        {
            if (channel < FirstTexelChannel || channel > LastTexelChannel)
            {
                throw new ArgumentOutOfRangeException(nameof(channel), channel, $"must be {FirstTexelChannel} to {LastTexelChannel}");
            }

            return TexelKeywordPrefix + channel;
        }

        private void Reactivate()
        {
            if (IsActive || (Application.isPlaying && isActiveAndEnabled))
            {
                var playing = IsPlaying;
                if (Activate() && playing)
                {
                    Play();
                }
            }
        }

        private string FindProblem(out ClothBakedClip timing, out int channel, out Shader shader)
        {
            timing = null;
            channel = NoTexelChannel;
            shader = null;
            if (_clip == null && _compressedClip == null)
            {
                return $"'{name}' has no baked clip to play";
            }

            if (_clip != null && _compressedClip != null)
            {
                return $"'{name}' has both raw clip '{_clip.name}' and compressed clip '{_compressedClip.name}'; leave one of them empty";
            }

            try
            {
                if (_compressedClip != null)
                {
                    _compressedClip.Validate();
                    timing = _compressedClip.Clip;
                }
                else
                {
                    _clip.Validate();
                    timing = _clip;
                }

                Playback.Validate();
            }
            catch (InvalidOperationException e)
            {
                return $"'{name}' cannot play: {e.Message}";
            }
            catch (ArgumentOutOfRangeException e)
            {
                return $"'{name}' cannot play: {e.Message}";
            }

            if (_compressedClip == null && _clip.PositionTexture == null)
            {
                return $"'{name}' cannot play cloth baked clip '{_clip.name}', which has no raw position texture";
            }

            var source = timing.SourceMesh;
            if (!source.isReadable)
            {
                return $"'{name}' cannot add texel coordinates to mesh '{source.name}', which is not readable";
            }

            channel = FindFreeTexelChannel(source);
            if (channel == NoTexelChannel)
            {
                return $"'{name}' finds no free UV channel ({FirstTexelChannel} to {LastTexelChannel}) in mesh '{source.name}' for texel coordinates";
            }

            shader = _material != null ? _material.shader : Resources.Load<Shader>(ShaderResourcePath);
            if (shader == null)
            {
                return $"'{name}' has no material and finds no shader at Resources/{ShaderResourcePath}";
            }

            return null;
        }

        private void Apply()
        {
            if (!IsActive)
            {
                return;
            }

            if (_usesCompressed ? _activeCompressed == null : _clip == null)
            {
                FallBack($"the baked clip of '{name}' was destroyed while playing");
                return;
            }

            ClothBakedClip timing;
            ClothBakedFrame frame;
            double clipTime;
            try
            {
                timing = _usesCompressed ? _activeCompressed.Clip : _clip;
                clipTime = ClothBakedTime.ClipTime(_playbackTime, Playback, timing);
                frame = timing.Sample(clipTime, Playback.Loop);
            }
            catch (InvalidOperationException e)
            {
                FallBack($"'{name}' stopped playing: {e.Message}");
                return;
            }
            catch (ArgumentOutOfRangeException e)
            {
                FallBack($"'{name}' stopped playing: {e.Message}");
                return;
            }

            Texture texture;
            Vector4 frames;
            if (_usesCompressed)
            {
                if (!WriteFrame(clipTime, frame))
                {
                    return;
                }

                texture = _frameTarget;
                // 書き出し先は混ぜ終えた 1 フレームだけを持つので、シェーダーには 0 番のフレームをそのまま引かせる。
                frames = Vector4.zero;
            }
            else
            {
                texture = _clip.PositionTexture;
                if (texture == null)
                {
                    FallBack($"'{name}' stopped playing: cloth baked clip '{_clip.name}' lost its position texture");
                    return;
                }

                frames = new Vector4(frame.From, frame.To, frame.Blend, 0f);
            }

            CurrentFrame = frame;
            _renderer.GetPropertyBlock(_block);
            _block.SetTexture(PositionsId, texture);
            _block.SetVector(FramesId, frames);
            _block.SetVector(LayoutId, new Vector4(timing.TextureWidth, timing.TextureHeight, 0f, 0f));
            _block.SetVector(BoundsMinId, timing.BoundsMin);
            _block.SetVector(BoundsSizeId, timing.BoundsMax - timing.BoundsMin);
            _renderer.SetPropertyBlock(_block);

            SyncLodRenderers();
            ApplyLodTransitionHeights();

            // どの段も同じ頂点を同じ位置テクスチャで動かすので、切り替わっても揺れが途切れないよう全段に同じ値を渡す。
            foreach (var lodRenderer in _lodRenderers)
            {
                if (lodRenderer != null)
                {
                    lodRenderer.SetPropertyBlock(_block);
                }
            }
        }

        // Playback を差し替えたときに切り替え高さを入れ直す。
        private void ApplyLodTransitionHeights()
        {
            if (_lodGroup == null)
            {
                return;
            }

            // GetLODs は呼ぶたびに配列を作るので、入れた高さを持っておき、違うときだけ呼ぶ。
            var applied = _appliedLodHeights;
            var changed = false;
            for (var level = 0; level < applied.Length; level++)
            {
                if (applied[level] != Playback.LodTransitionHeight(level, applied.Length))
                {
                    changed = true;
                    break;
                }
            }

            if (!changed)
            {
                return;
            }

            var groupLods = _lodGroup.GetLODs();
            for (var level = 0; level < groupLods.Length; level++)
            {
                var height = Playback.LodTransitionHeight(level, groupLods.Length);
                groupLods[level].screenRelativeTransitionHeight = height;
                applied[level] = height;
            }

            _lodGroup.SetLODs(groupLods);
        }

        // Mesh LOD (Mesh.lodCount と Mesh.SetLod) を使わないのは、切り替わる距離が Unity の作った段の誤差から決めた選び方の曲線に任され、
        // meshopt で作った段を画面の高さの割合で切り替えるようデータで決められないため。
        private void BuildLodGroup(ClothBakedClip clip, Material[] materials)
        {
            var lods = clip.Lods;
            _lodRoot = new GameObject($"{name} (baked LODs)")
            {
                hideFlags = HideFlags.HideAndDontSave,
                layer = gameObject.layer,
            };
            _lodRoot.transform.SetParent(transform, false);

            var groupLods = new LOD[lods.Count];
            _appliedLodHeights = new float[lods.Count];
            for (var level = 0; level < lods.Count; level++)
            {
                Mesh mesh;
                if (level == 0)
                {
                    mesh = _mesh;
                }
                else
                {
                    mesh = Instantiate(_mesh);
                    mesh.name = $"{clip.SourceMesh.name} (baked playback LOD{level})";
                    mesh.hideFlags = HideFlags.DontSave;
                    ApplyIndices(mesh, clip.SourceMesh, lods[level]);
                    mesh.bounds = _mesh.bounds;
                    _lodMeshes.Add(mesh);
                }

                var child = new GameObject($"LOD{level}") { hideFlags = HideFlags.HideAndDontSave, layer = gameObject.layer };
                child.transform.SetParent(_lodRoot.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var lodRenderer = child.AddComponent<MeshRenderer>();
                CopyRendererSettings(_renderer, lodRenderer);
                lodRenderer.sharedMaterials = materials;
                _lodRenderers.Add(lodRenderer);
                _appliedLodHeights[level] = Playback.LodTransitionHeight(level, lods.Count);
                groupLods[level] = new LOD(_appliedLodHeights[level], new Renderer[] { lodRenderer });
            }

            _lodGroup = _lodRoot.AddComponent<LODGroup>();
            _lodGroup.SetLODs(groupLods);
            _lodGroup.RecalculateBounds();

            // 子が LOD0 から描くので、自分のレンダラーで同じ布を二重に描かないよう止める。
            _previousForceRenderingOff = _renderer.forceRenderingOff;
            _renderer.forceRenderingOff = true;
            _hidesOwnRenderer = true;
        }

        // 止めている間も毎フレーム呼ばれるので、同じフレームはもう一度展開しない。書き出し先が失われたときだけ書き直す。
        private bool WriteFrame(double clipTime, ClothBakedFrame frame)
        {
            if (_writtenFrame.HasValue && _writtenFrame.Value.Equals(frame) && _frameTarget.IsCreated())
            {
                return true;
            }

            try
            {
                _activeCompressed.Write(clipTime, Playback.Loop, _frameTarget);
            }
            catch (InvalidOperationException e)
            {
                FallBack($"'{name}' stopped playing compressed clip '{_activeCompressed.name}': {e.Message}");
                return false;
            }
            catch (ArgumentException e)
            {
                FallBack($"'{name}' stopped playing compressed clip '{_activeCompressed.name}': {e.Message}");
                return false;
            }
            catch (InvalidDataException e)
            {
                FallBack($"'{name}' stopped playing compressed clip '{_activeCompressed.name}': {e.Message}");
                return false;
            }

            _writtenFrame = frame;
            return true;
        }

        private bool ReachedEnd()
        {
            var end = EndTime();
            return end.HasValue && _playbackTime >= end.Value;
        }

        // 長さは clip の中身から決まるので、壊れた clip では null を返し、止めて知らせるのは Apply に任せる。
        private double? EndTime()
        {
            var speed = Math.Abs(Playback.Speed);
            if (Playback.Loop || speed == 0d || !IsActive)
            {
                return null;
            }

            try
            {
                var timing = _usesCompressed ? (_activeCompressed == null ? null : _activeCompressed.Clip) : _clip;
                return timing == null ? (double?)null : timing.Duration(false) / speed;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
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
                Debug.LogWarning($"{ClothDeformer.LogTag} {message}", this);
            }
        }

        // Compute Shader で直に書けるときは書き込み口を付け、展開した後に作業用から写す手間を省く。
        private static RenderTexture BuildFrameTarget(ClothBakedClip timing)
        {
            var target = new RenderTexture(timing.TextureWidth, timing.TextureHeight, 0, ClothBakedClip.PositionFormat)
            {
                name = $"{timing.name} (baked frame)",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                enableRandomWrite = SystemInfo.supportsComputeShaders
                    && SystemInfo.IsFormatSupported(ClothBakedClip.PositionFormat, GraphicsFormatUsage.LoadStore),
            };
            target.Create();
            return target;
        }

        // 元のメッシュはほかでも使うアセットなので、テクセル座標は複製に書く。
        private static Mesh BuildMesh(ClothBakedClip clip, int channel, ClothBakedLod lod)
        {
            var source = clip.SourceMesh;
            var mesh = Object.Instantiate(source);
            mesh.name = $"{source.name} (baked playback)";
            mesh.hideFlags = HideFlags.DontSave;
            if (lod != null)
            {
                ApplyIndices(mesh, source, lod);
            }

            var texels = new Vector2[clip.VertexCount];
            for (var i = 0; i < texels.Length; i++)
            {
                var texel = clip.Texels[i];
                texels[i] = new Vector2(texel.x, texel.y);
            }

            mesh.SetUVs(channel, texels);

            // 頂点はシェーダーが位置テクスチャで動かすので、見切りには元の形ではなく焼いた範囲を使う。
            var bounds = new Bounds();
            bounds.SetMinMax(clip.BoundsMin, clip.BoundsMax);
            mesh.bounds = bounds;
            return mesh;
        }

        // 見切りは焼いた範囲で後から決め直すので、index を入れ替えるときに形から計算し直させない。
        private static void ApplyIndices(Mesh mesh, Mesh source, ClothBakedLod lod)
        {
            for (var subMesh = 0; subMesh < lod.SubMeshCount; subMesh++)
            {
                mesh.SetIndices(lod.CopySubMeshIndices(subMesh), source.GetTopology(subMesh), subMesh, false);
            }
        }

        // 自分のレンダラーは LOD の子に描かせる間ずっと止めているので、隠したいかどうかはここで受け、子へ写す。
        public bool ForceRenderingOff
        {
            get => _hidesOwnRenderer ? _previousForceRenderingOff : GetComponent<MeshRenderer>().forceRenderingOff;
            set
            {
                if (_hidesOwnRenderer)
                {
                    _previousForceRenderingOff = value;
                    SyncLodRenderers();
                }
                else
                {
                    GetComponent<MeshRenderer>().forceRenderingOff = value;
                }
            }
        }

        private void SyncLodRenderers()
        {
            if (!_hidesOwnRenderer || _renderer == null)
            {
                return;
            }

            // 隠している間に元のレンダラーへ false を書かれたら、見せたいと受け取って隠し直す。true は隠している値と見分けられないので ForceRenderingOff で受ける。
            if (!_renderer.forceRenderingOff)
            {
                _previousForceRenderingOff = false;
                _renderer.forceRenderingOff = true;
            }

            foreach (var lodRenderer in _lodRenderers)
            {
                if (lodRenderer == null)
                {
                    continue;
                }

                CopyRendererSettings(_renderer, lodRenderer);
                lodRenderer.enabled = _renderer.enabled;
                lodRenderer.forceRenderingOff = _previousForceRenderingOff;
            }
        }

        private static void CopyRendererSettings(MeshRenderer from, MeshRenderer to)
        {
            to.gameObject.layer = from.gameObject.layer;
            to.shadowCastingMode = from.shadowCastingMode;
            to.receiveShadows = from.receiveShadows;
            to.lightProbeUsage = from.lightProbeUsage;
            to.reflectionProbeUsage = from.reflectionProbeUsage;
            to.probeAnchor = from.probeAnchor;
            to.motionVectorGenerationMode = from.motionVectorGenerationMode;
            to.allowOcclusionWhenDynamic = from.allowOcclusionWhenDynamic;
            to.renderingLayerMask = from.renderingLayerMask;
            to.sortingLayerID = from.sortingLayerID;
            to.sortingOrder = from.sortingOrder;
        }

        // キーワードは MaterialPropertyBlock で渡せず、差し替えたマテリアルのアセットも書き換えたくないので、複製に付ける。
        private static Material BuildMaterial(Material template, Shader shader, int channel)
        {
            var material = template != null ? new Material(template) : new Material(shader);
            material.name = $"{(template != null ? template.name : shader.name)} (baked playback)";
            material.hideFlags = HideFlags.DontSave;
            for (var c = FirstTexelChannel; c <= LastTexelChannel; c++)
            {
                if (c == channel)
                {
                    material.EnableKeyword(TexelKeyword(c));
                }
                else
                {
                    material.DisableKeyword(TexelKeyword(c));
                }
            }

            return material;
        }

        private static VertexAttribute TexCoord(int channel)
        {
            return (VertexAttribute)((int)VertexAttribute.TexCoord0 + channel);
        }

        private static void DestroyOwned(Object owned)
        {
            if (owned == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(owned);
            }
            else
            {
                DestroyImmediate(owned);
            }
        }
    }
}

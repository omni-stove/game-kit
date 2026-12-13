using System;
using System.Collections.Generic;
using UnityEngine;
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

        [SerializeField, Tooltip("再生する焼いた布。各フレームの位置テクスチャを持つものを入れる")]
        private ClothBakedClip _clip;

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

        public ClothBakedClip Clip
        {
            get => _clip;
            set
            {
                _clip = value;
                Reactivate();
            }
        }

        public ClothPlaybackSpec Playback
        {
            get => _playback ??= new ClothPlaybackSpec();
            set
            {
                _playback = value ?? new ClothPlaybackSpec();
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

        public ClothBakedFrame CurrentFrame { get; private set; }

        public int TexelChannel { get; private set; } = NoTexelChannel;

        public Mesh PlaybackMesh => IsActive ? _mesh : null;

        public Material PlaybackMaterial => IsActive ? _playbackMaterial : null;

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

            if (IsPlaying && _clip != null)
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
            var problem = FindProblem(out var channel, out var shader);
            if (problem != null)
            {
                WarnOnce(problem);
                return false;
            }

            _filter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _previousMesh = _filter.sharedMesh;
            _previousMaterials = _renderer.sharedMaterials;

            _mesh = BuildMesh(_clip, channel);
            _playbackMaterial = BuildMaterial(_material, shader, channel);
            var materials = new Material[Mathf.Max(1, _mesh.subMeshCount)];
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = _playbackMaterial;
            }

            _filter.sharedMesh = _mesh;
            _renderer.sharedMaterials = materials;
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

                _renderer.SetPropertyBlock(null);
            }

            DestroyOwned(_mesh);
            DestroyOwned(_playbackMaterial);
            _mesh = null;
            _playbackMaterial = null;
            _previousMesh = null;
            _previousMaterials = null;
            _filter = null;
            _renderer = null;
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

        private string FindProblem(out int channel, out Shader shader)
        {
            channel = NoTexelChannel;
            shader = null;
            if (_clip == null)
            {
                return $"'{name}' has no baked clip to play";
            }

            try
            {
                _clip.Validate();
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

            if (_clip.PositionTexture == null)
            {
                return $"'{name}' cannot play cloth baked clip '{_clip.name}', which has no raw position texture";
            }

            var source = _clip.SourceMesh;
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

            if (_clip == null)
            {
                FallBack($"the baked clip of '{name}' was destroyed while playing");
                return;
            }

            ClothBakedFrame frame;
            try
            {
                frame = ClothBakedTime.Evaluate(_playbackTime, Playback, _clip);
            }
            catch (ArgumentOutOfRangeException e)
            {
                FallBack($"'{name}' stopped playing: {e.Message}");
                return;
            }

            var texture = _clip.PositionTexture;
            if (texture == null)
            {
                FallBack($"'{name}' stopped playing: cloth baked clip '{_clip.name}' lost its position texture");
                return;
            }

            CurrentFrame = frame;
            _renderer.GetPropertyBlock(_block);
            _block.SetTexture(PositionsId, texture);
            _block.SetVector(FramesId, new Vector4(frame.From, frame.To, frame.Blend, 0f));
            _block.SetVector(LayoutId, new Vector4(_clip.TextureWidth, _clip.TextureHeight, 0f, 0f));
            _block.SetVector(BoundsMinId, _clip.BoundsMin);
            _block.SetVector(BoundsSizeId, _clip.BoundsMax - _clip.BoundsMin);
            _renderer.SetPropertyBlock(_block);
        }

        private bool ReachedEnd()
        {
            var end = EndTime();
            return end.HasValue && _playbackTime >= end.Value;
        }

        private double? EndTime()
        {
            var speed = Math.Abs(Playback.Speed);
            if (Playback.Loop || speed == 0d || _clip == null)
            {
                return null;
            }

            return _clip.Duration(false) / speed;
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

        // 元のメッシュはほかでも使うアセットなので、テクセル座標は複製に書く。
        private static Mesh BuildMesh(ClothBakedClip clip, int channel)
        {
            var source = clip.SourceMesh;
            var mesh = Object.Instantiate(source);
            mesh.name = $"{source.name} (baked playback)";
            mesh.hideFlags = HideFlags.DontSave;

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

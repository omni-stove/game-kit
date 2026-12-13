using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    [CreateAssetMenu(fileName = "ClothDctClip", menuName = "Game Kit/Cloth DCT Clip")]
    public sealed class ClothDctClip : ScriptableObject, IClothBakedFrameSource
    {
        [SerializeField, Min(0f), Tooltip("焼いたフレームレート (fps)")]
        private float _frameRate = ClothBakeSpec.DefaultFrameRate;

        [SerializeField, Min(0), Tooltip("焼いたフレームの数")]
        private int _frameCount;

        [SerializeField, Min(0), Tooltip("元メッシュの頂点の数")]
        private int _vertexCount;

        [SerializeField, Min(0), Tooltip("1 フレーム分の位置テクスチャの幅")]
        private int _textureWidth;

        [SerializeField, Min(0), Tooltip("1 フレーム分の位置テクスチャの高さ")]
        private int _textureHeight;

        [SerializeField, Tooltip("位置を 0..1 に正規化したバウンディングの最小")]
        private Vector3 _boundsMin;

        [SerializeField, Tooltip("位置を 0..1 に正規化したバウンディングの最大")]
        private Vector3 _boundsMax;

        [SerializeField, Tooltip("頂点ごとの位置テクスチャのテクセル")]
        private int2[] _texels = Array.Empty<int2>();

        [SerializeField, Tooltip("焼いた元のメッシュ")]
        private Mesh _sourceMesh;

        [SerializeField, Tooltip("焼いた clip から引き継いだ LOD の段。頂点は共有するので、どの段も同じ位置で動く。空なら LOD を持たない")]
        private ClothBakedLod[] _lods = Array.Empty<ClothBakedLod>();

        [SerializeField, Min(0), Tooltip("横に並ぶ 8x8 ブロックの数")]
        private int _blocksX;

        [SerializeField, Min(0), Tooltip("縦に並ぶ 8x8 ブロックの数")]
        private int _blocksY;

        [SerializeField, Tooltip("正規化した X・Y・Z ごとの量子化の刻み")]
        private Vector3 _steps;

        [SerializeField, Min(0f), Tooltip("圧縮で許した位置のずれ (mm)")]
        private float _toleranceMillimeters = ClothBakeSpec.DefaultToleranceMillimeters;

        [SerializeField, HideInInspector]
        private byte[] _data = Array.Empty<byte>();

        [SerializeField, HideInInspector]
        private int[] _frameOffsets = Array.Empty<int>();

        [SerializeField, Tooltip("展開に使う Compute Shader。空なら Resources の既定を使う")]
        private ComputeShader _decodeShader;

        private readonly Dictionary<RenderTexture, ClothDctPlayback> _playbacks = new Dictionary<RenderTexture, ClothDctPlayback>();
        private readonly List<RenderTexture> _released = new List<RenderTexture>();
        private ClothBakedClip _clip;

        public float FrameRate => _frameRate;

        public int FrameCount => _frameCount;

        public int VertexCount => _vertexCount;

        public int TextureWidth => _textureWidth;

        public int TextureHeight => _textureHeight;

        public Vector3 BoundsMin => _boundsMin;

        public Vector3 BoundsMax => _boundsMax;

        public IReadOnlyList<int2> Texels => _texels ?? Array.Empty<int2>();

        public Mesh SourceMesh => _sourceMesh;

        public IReadOnlyList<ClothBakedLod> Lods => _lods ?? Array.Empty<ClothBakedLod>();

        public int BlocksX => _blocksX;

        public int BlocksY => _blocksY;

        public Vector3 Steps => _steps;

        public float ToleranceMillimeters => _toleranceMillimeters;

        public int CompressedByteCount => (_data?.Length ?? 0) + (_frameOffsets?.Length ?? 0) * sizeof(int);

        public ComputeShader DecodeShader
        {
            get => _decodeShader;
            set
            {
                _decodeShader = value;
                ReleaseAll();
            }
        }

        // 再生側は ClothBakedClip の時刻の扱いと検証をそのまま使うので、同じ中身の clip を持たずにその場で作る。生の位置テクスチャは持たない。
        public ClothBakedClip Clip
        {
            get
            {
                if (_clip == null)
                {
                    _clip = BuildClip();
                }

                return _clip;
            }
        }

        public void Set(ClothBakedClip source, ClothDctEncoded encoded, float toleranceMillimeters)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (encoded == null)
            {
                throw new ArgumentNullException(nameof(encoded));
            }

            if (!(toleranceMillimeters >= 0f) || float.IsInfinity(toleranceMillimeters))
            {
                throw new ArgumentOutOfRangeException(nameof(toleranceMillimeters), toleranceMillimeters, "must be finite and not negative");
            }

            source.Validate();
            if (encoded.Grid.Width != source.TextureWidth || encoded.Grid.Height != source.TextureHeight)
            {
                throw new ArgumentException(
                    $"the encoded {encoded.Grid} does not match the {source.TextureWidth}x{source.TextureHeight} of clip '{source.name}'", nameof(encoded));
            }

            if (encoded.FrameCount != source.FrameCount)
            {
                throw new ArgumentException(
                    $"the encoded {encoded.FrameCount} frames do not match the {source.FrameCount} of clip '{source.name}'", nameof(encoded));
            }

            var texels = new int2[source.Texels.Count];
            for (var i = 0; i < texels.Length; i++)
            {
                texels[i] = source.Texels[i];
            }

            var steps = encoded.CopySteps();
            ReleaseAll();
            _frameRate = source.FrameRate;
            _frameCount = source.FrameCount;
            _vertexCount = source.VertexCount;
            _textureWidth = source.TextureWidth;
            _textureHeight = source.TextureHeight;
            _boundsMin = source.BoundsMin;
            _boundsMax = source.BoundsMax;
            _texels = texels;
            _sourceMesh = source.SourceMesh;
            _lods = CloneLods(source.Lods);
            _blocksX = encoded.Grid.BlocksX;
            _blocksY = encoded.Grid.BlocksY;
            _steps = new Vector3(steps[0], steps[1], steps[2]);
            _toleranceMillimeters = toleranceMillimeters;
            _data = encoded.CopyData();
            _frameOffsets = encoded.CopyFrameOffsets();
        }

        // 保存先にある clip を差し替えるときに、そのアセットを指している参照を切らずに中身だけを入れ替える。
        public void CopyFrom(ClothDctClip other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            if (other == this)
            {
                return;
            }

            other.Validate();
            ReleaseAll();
            _frameRate = other._frameRate;
            _frameCount = other._frameCount;
            _vertexCount = other._vertexCount;
            _textureWidth = other._textureWidth;
            _textureHeight = other._textureHeight;
            _boundsMin = other._boundsMin;
            _boundsMax = other._boundsMax;
            _texels = (int2[])other._texels.Clone();
            _sourceMesh = other._sourceMesh;
            _lods = CloneLods(other.Lods);
            _blocksX = other._blocksX;
            _blocksY = other._blocksY;
            _steps = other._steps;
            _toleranceMillimeters = other._toleranceMillimeters;
            _data = (byte[])(other._data ?? Array.Empty<byte>()).Clone();
            _frameOffsets = (int[])other._frameOffsets.Clone();
            _decodeShader = other._decodeShader;
        }

        // アセットに保存された中身は Unity が直に書き戻すので、再生を始める前にここで確かめる。
        public void Validate()
        {
            ReleaseClip();
            _clip = BuildClip();
        }

        public ClothDctDecoder CreateDecoder()
        {
            var clip = Clip;
            return new ClothDctDecoder(new ClothDctGrid(clip.TextureWidth, clip.TextureHeight), StepArray(), _data ?? Array.Empty<byte>(), _frameOffsets);
        }

        public ClothDctPlayback CreatePlayback(bool allowGpu = true)
        {
            return new ClothDctPlayback(CreateDecoder(), _decodeShader, allowGpu);
        }

        // 同じ clip を複数の布が別々の時刻で流せるよう、展開の途中結果は書き出し先ごとに持つ。
        public ClothBakedFrame Write(double clipTime, bool loop, RenderTexture target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var clip = Clip;
            clip.CheckTarget(target);
            var frame = clip.Sample(clipTime, loop);
            PruneDestroyedTargets();
            if (!_playbacks.TryGetValue(target, out var playback))
            {
                playback = CreatePlayback();
                _playbacks.Add(target, playback);
            }

            playback.Write(frame, target);
            return frame;
        }

        public bool UsesGpu(RenderTexture target)
        {
            return target != null && _playbacks.TryGetValue(target, out var playback) && playback.UsesGpu;
        }

        public void Release(RenderTexture target)
        {
            if (target is null || !_playbacks.TryGetValue(target, out var playback))
            {
                return;
            }

            playback.Dispose();
            _playbacks.Remove(target);
        }

        public void ReleaseAll()
        {
            foreach (var playback in _playbacks.Values)
            {
                playback.Dispose();
            }

            _playbacks.Clear();
            ReleaseClip();
        }

        private void OnValidate()
        {
            ReleaseAll();
        }

        private void OnDisable()
        {
            ReleaseAll();
        }

        private void PruneDestroyedTargets()
        {
            _released.Clear();
            foreach (var target in _playbacks.Keys)
            {
                if (target == null)
                {
                    _released.Add(target);
                }
            }

            foreach (var target in _released)
            {
                _playbacks[target].Dispose();
                _playbacks.Remove(target);
            }

            _released.Clear();
        }

        private ClothBakedClip BuildClip()
        {
            var error = CheckEncoding();
            if (error != null)
            {
                throw new InvalidOperationException($"cloth dct clip '{SourceName}' {error}");
            }

            var clip = CreateInstance<ClothBakedClip>();
            clip.name = SourceName;
            clip.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                clip.Set(
                    _frameRate, _frameCount, _vertexCount, _textureWidth, _textureHeight, _boundsMin, _boundsMax, _texels ?? Array.Empty<int2>(), _sourceMesh);
                clip.SetLods(Lods);
                return clip;
            }
            catch (ArgumentException e)
            {
                DestroyClip(clip);
                throw new InvalidOperationException($"cloth dct clip '{SourceName}' does not hold a valid clip: {e.Message}", e);
            }
        }

        private string CheckEncoding()
        {
            if (_textureWidth < 1 || _textureHeight < 1 || _textureWidth > ClothDctGrid.MaxSize || _textureHeight > ClothDctGrid.MaxSize)
            {
                return $"has a {_textureWidth}x{_textureHeight} position texture";
            }

            var grid = new ClothDctGrid(_textureWidth, _textureHeight);
            if (_blocksX != grid.BlocksX || _blocksY != grid.BlocksY)
            {
                return $"has {_blocksX}x{_blocksY} blocks, but {grid} needs {grid.BlocksX}x{grid.BlocksY}";
            }

            for (var c = 0; c < ClothDctCodec.ChannelCount; c++)
            {
                var step = _steps[c];
                if (!(step >= ClothDctCodec.MinStep && step <= ClothDctCodec.MaxStep))
                {
                    return $"has the step {step} on channel {c}, outside {ClothDctCodec.MinStep} to {ClothDctCodec.MaxStep}";
                }
            }

            var data = _data ?? Array.Empty<byte>();
            var offsets = _frameOffsets ?? Array.Empty<int>();
            if (offsets.Length != _frameCount + 1)
            {
                return $"has {offsets.Length} frame offsets for {_frameCount} frames";
            }

            return ClothDctDecoder.CheckOffsets(offsets, data.Length);
        }

        private static ClothBakedLod[] CloneLods(IReadOnlyList<ClothBakedLod> lods)
        {
            var copies = new ClothBakedLod[lods.Count];
            for (var i = 0; i < copies.Length; i++)
            {
                copies[i] = lods[i]?.Clone();
            }

            return copies;
        }

        private float[] StepArray()
        {
            return new[] { _steps.x, _steps.y, _steps.z };
        }

        private void ReleaseClip()
        {
            DestroyClip(_clip);
            _clip = null;
        }

        private static void DestroyClip(ClothBakedClip clip)
        {
            if (clip == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(clip);
            }
            else
            {
                DestroyImmediate(clip);
            }
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed)" : name;
    }
}

using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace GameKit.Cloth
{
    [CreateAssetMenu(fileName = "ClothBakedClip", menuName = "Game Kit/Cloth Baked Clip")]
    public sealed class ClothBakedClip : ScriptableObject
    {
        public const GraphicsFormat PositionFormat = GraphicsFormat.R16G16B16A16_SFloat;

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

        [SerializeField, Tooltip("各フレームの正規化した位置を下のフレームから順に縦に積んだ RGBAHalf のテクスチャ。圧縮して持つ clip では空")]
        private Texture2D _positionTexture;

        [SerializeField, Tooltip("LOD の段。0 番が元のメッシュの index で、後ろほど三角形が少ない。どの段も元のメッシュの頂点を共有する。空なら LOD を持たない")]
        private ClothBakedLod[] _lods = Array.Empty<ClothBakedLod>();

        public float FrameRate => _frameRate;

        public int FrameCount => _frameCount;

        public int VertexCount => _vertexCount;

        public int TextureWidth => _textureWidth;

        public int TextureHeight => _textureHeight;

        public Vector3 BoundsMin => _boundsMin;

        public Vector3 BoundsMax => _boundsMax;

        public IReadOnlyList<int2> Texels => _texels ?? Array.Empty<int2>();

        public Mesh SourceMesh => _sourceMesh;

        public Texture2D PositionTexture => _positionTexture;

        public IReadOnlyList<ClothBakedLod> Lods => _lods ?? Array.Empty<ClothBakedLod>();

        public void Set(
            float frameRate,
            int frameCount,
            Vector3 boundsMin,
            Vector3 boundsMax,
            ClothTexelPlacement placement,
            Mesh sourceMesh,
            Texture2D positionTexture = null)
        {
            if (placement == null)
            {
                throw new ArgumentNullException(nameof(placement));
            }

            var texels = new int2[placement.VertexCount];
            for (var i = 0; i < texels.Length; i++)
            {
                texels[i] = placement.Texels[i];
            }

            Set(
                frameRate,
                frameCount,
                placement.VertexCount,
                placement.Width,
                placement.Height,
                boundsMin,
                boundsMax,
                texels,
                sourceMesh,
                positionTexture);
        }

        // 中身が食い違ったまま保存されないよう、すべて確かめてから書き換える。
        public void Set(
            float frameRate,
            int frameCount,
            int vertexCount,
            int textureWidth,
            int textureHeight,
            Vector3 boundsMin,
            Vector3 boundsMax,
            int2[] texels,
            Mesh sourceMesh,
            Texture2D positionTexture = null)
        {
            if (texels == null)
            {
                throw new ArgumentNullException(nameof(texels));
            }

            var error = Check(
                frameRate, frameCount, vertexCount, textureWidth, textureHeight, boundsMin, boundsMax, texels, sourceMesh, positionTexture, Lods);
            if (error != null)
            {
                throw new ArgumentException($"cloth baked clip '{SourceName}' {error}");
            }

            _frameRate = frameRate;
            _frameCount = frameCount;
            _vertexCount = vertexCount;
            _textureWidth = textureWidth;
            _textureHeight = textureHeight;
            _boundsMin = boundsMin;
            _boundsMax = boundsMax;
            _texels = (int2[])texels.Clone();
            _sourceMesh = sourceMesh;
            _positionTexture = positionTexture;
        }

        // 空を渡すと LOD を持たない clip に戻る。どれかが元のメッシュと食い違えば何も書き換えない。
        public void SetLods(IReadOnlyList<ClothBakedLod> lods)
        {
            if (lods == null)
            {
                throw new ArgumentNullException(nameof(lods));
            }

            var copies = new ClothBakedLod[lods.Count];
            for (var i = 0; i < copies.Length; i++)
            {
                copies[i] = lods[i]?.Clone() ?? throw new ArgumentException($"LOD {i} is null", nameof(lods));
            }

            var error = CheckLods(copies, _sourceMesh, _vertexCount);
            if (error != null)
            {
                throw new ArgumentException($"cloth baked clip '{SourceName}' {error}", nameof(lods));
            }

            _lods = copies;
        }

        // アセットに保存された中身は Unity が直に書き戻すので、再生や書き出しを始める前にここで確かめる。
        public void Validate()
        {
            var error = Check(
                _frameRate,
                _frameCount,
                _vertexCount,
                _textureWidth,
                _textureHeight,
                _boundsMin,
                _boundsMax,
                _texels ?? Array.Empty<int2>(),
                _sourceMesh,
                _positionTexture,
                Lods);
            if (error != null)
            {
                throw new InvalidOperationException($"cloth baked clip '{SourceName}' {error}");
            }
        }

        public void CheckTarget(RenderTexture target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (target.graphicsFormat != PositionFormat)
            {
                throw new ArgumentException(
                    $"cloth baked clip '{SourceName}' writes {PositionFormat}, but the target is {target.graphicsFormat}", nameof(target));
            }

            if (target.width != _textureWidth || target.height != _textureHeight)
            {
                throw new ArgumentException(
                    $"cloth baked clip '{SourceName}' writes {_textureWidth}x{_textureHeight}, but the target is {target.width}x{target.height}",
                    nameof(target));
            }
        }

        public ClothBakedFrame Sample(double clipTime, bool loop)
        {
            return ClothBakedTime.Sample(clipTime, _frameRate, _frameCount, loop);
        }

        public double Duration(bool loop)
        {
            return ClothBakedTime.Duration(_frameRate, _frameCount, loop);
        }

        // 幅 0 の軸は割ると NaN になるので、その軸はどの位置も 0 に寄せる。
        public Vector3 Normalize(Vector3 position)
        {
            var size = _boundsMax - _boundsMin;
            return new Vector3(
                size.x > 0f ? (position.x - _boundsMin.x) / size.x : 0f,
                size.y > 0f ? (position.y - _boundsMin.y) / size.y : 0f,
                size.z > 0f ? (position.z - _boundsMin.z) / size.z : 0f);
        }

        public Vector3 Denormalize(Vector3 normalized)
        {
            return _boundsMin + Vector3.Scale(normalized, _boundsMax - _boundsMin);
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed)" : name;

        private static string Check(
            float frameRate,
            int frameCount,
            int vertexCount,
            int textureWidth,
            int textureHeight,
            Vector3 boundsMin,
            Vector3 boundsMax,
            int2[] texels,
            Mesh sourceMesh,
            Texture2D positionTexture,
            IReadOnlyList<ClothBakedLod> lods)
        {
            if (!(frameRate > 0f) || float.IsInfinity(frameRate))
            {
                return $"has frame rate {frameRate}, which is not finite and positive";
            }

            if (frameCount < 1)
            {
                return $"has {frameCount} frames, fewer than 1";
            }

            if (vertexCount < 1)
            {
                return $"has {vertexCount} vertices, fewer than 1";
            }

            if (textureWidth < 1 || textureHeight < 1)
            {
                return $"has a {textureWidth}x{textureHeight} position texture";
            }

            if (!IsFinite(boundsMin) || !IsFinite(boundsMax))
            {
                return $"has bounds {boundsMin} to {boundsMax}, which are not finite";
            }

            if (boundsMin.x > boundsMax.x || boundsMin.y > boundsMax.y || boundsMin.z > boundsMax.z)
            {
                return $"has bounds min {boundsMin} above max {boundsMax}";
            }

            if (texels.Length != vertexCount)
            {
                return $"has {texels.Length} texels for {vertexCount} vertices";
            }

            for (var i = 0; i < texels.Length; i++)
            {
                var t = texels[i];
                if (t.x < 0 || t.x >= textureWidth || t.y < 0 || t.y >= textureHeight)
                {
                    return $"places vertex {i} at {t.x},{t.y} outside {textureWidth}x{textureHeight}";
                }
            }

            if (sourceMesh == null)
            {
                return "has no source mesh";
            }

            if (sourceMesh.vertexCount != vertexCount)
            {
                return $"has {vertexCount} vertices, but source mesh '{sourceMesh.name}' has {sourceMesh.vertexCount}";
            }

            var lodError = CheckLods(lods, sourceMesh, vertexCount);
            if (lodError != null)
            {
                return lodError;
            }

            return positionTexture != null ? CheckPositionTexture(positionTexture, frameCount, textureWidth, textureHeight) : null;
        }

        private static string CheckLods(IReadOnlyList<ClothBakedLod> lods, Mesh sourceMesh, int vertexCount)
        {
            if (lods.Count == 0)
            {
                return null;
            }

            if (sourceMesh == null)
            {
                return "has LODs but no source mesh";
            }

            for (var i = 0; i < lods.Count; i++)
            {
                if (lods[i] == null)
                {
                    return $"is missing LOD {i}";
                }

                var error = lods[i].Check(sourceMesh.subMeshCount, vertexCount);
                if (error != null)
                {
                    return $"LOD {i} {error}";
                }
            }

            return null;
        }

        private static string CheckPositionTexture(Texture2D texture, int frameCount, int textureWidth, int textureHeight)
        {
            if (texture.graphicsFormat != PositionFormat)
            {
                return $"needs a {PositionFormat} position texture, but '{texture.name}' is {texture.graphicsFormat}";
            }

            var stackedHeight = (long)textureHeight * frameCount;
            if (texture.width != textureWidth || texture.height != stackedHeight)
            {
                return $"stacks {frameCount} frames of {textureWidth}x{textureHeight} into a {textureWidth}x{stackedHeight} position texture, "
                    + $"but '{texture.name}' is {texture.width}x{texture.height}";
            }

            return null;
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
                && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
                && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }
    }
}

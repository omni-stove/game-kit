using System;
using GameKit.Meshes;
using UnityEngine;

namespace GameKit.Cloth
{
    [Serializable]
    public sealed class ClothBakeSpec
    {
        public const float DefaultFrameRate = 30f;
        public const float DefaultDuration = 2f;
        public const float DefaultWarmUpSeconds = 0f;
        public const float DefaultToleranceMillimeters = 1f;
        public const ClothTexelLayoutKind DefaultTexelLayout = ClothTexelLayoutKind.Linear;

        [SerializeField, Min(1f), Tooltip("焼くフレームレート (fps)")]
        private float _frameRate = DefaultFrameRate;

        [SerializeField, Min(0f), Tooltip("焼く長さ (秒)")]
        private float _duration = DefaultDuration;

        [SerializeField, Min(0f), Tooltip("焼き始める前に布を動かしておく長さ (秒)。止まった形から揺れが落ち着くまでを飛ばし、ループの継ぎ目で形が飛ばないようにする")]
        private float _warmUpSeconds = DefaultWarmUpSeconds;

        [SerializeField, Min(0f), Tooltip("圧縮で許す位置のずれ (mm)")]
        private float _toleranceMillimeters = DefaultToleranceMillimeters;

        [SerializeField, Tooltip("頂点を位置テクスチャのどこに置くか")]
        private ClothTexelLayoutKind _texelLayout = DefaultTexelLayout;

        [SerializeField, Tooltip("焼いた clip に持たせる LOD の作り方。段が空なら LOD を作らない。頂点の番号で位置テクスチャを引くので、頂点の並べ替え (OptimizeVertexFetch) は切っておく")]
        private MeshLodSpec _lod = MeshLodSpec.Empty();

        public float FrameRate
        {
            get => _frameRate;
            set
            {
                if (!(value >= 1f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(FrameRate), value, "must be a finite frame rate of at least 1 fps");
                }

                _frameRate = value;
            }
        }

        public float Duration
        {
            get => _duration;
            set => _duration = NonNegative(value, nameof(Duration));
        }

        public float WarmUpSeconds
        {
            get => _warmUpSeconds;
            set => _warmUpSeconds = NonNegative(value, nameof(WarmUpSeconds));
        }

        public float ToleranceMillimeters
        {
            get => _toleranceMillimeters;
            set => _toleranceMillimeters = NonNegative(value, nameof(ToleranceMillimeters));
        }

        public ClothTexelLayoutKind TexelLayout
        {
            get => _texelLayout;
            set
            {
                if (!Enum.IsDefined(typeof(ClothTexelLayoutKind), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(TexelLayout), value, "is not a texel layout");
                }

                _texelLayout = value;
            }
        }

        public MeshLodSpec Lod
        {
            get => _lod ??= MeshLodSpec.Empty();
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(Lod));
                }

                ValidateLod(value);
                _lod = value.Clone();
            }
        }

        public bool MakesLods => !Lod.IsEmpty;

        // 0.7 秒 × 30fps のように割り切れるはずの積が float で 20.99... になり 1 枚欠けるので、わずかに足してから切り捨てる。
        public int FrameCount => Mathf.FloorToInt(_duration * _frameRate + FrameCountEpsilon) + 1;

        // 焼くフレームと同じ刻みで進めるので、助走もフレームの数に直す。
        public int WarmUpFrameCount => Mathf.FloorToInt(_warmUpSeconds * _frameRate + FrameCountEpsilon);

        private const float FrameCountEpsilon = 1e-3f;

        // Inspector で入った値は setter を通らないので、焼き始める前にここで同じ範囲かを見る。
        public void Validate()
        {
            FrameRate = _frameRate;
            Duration = _duration;
            WarmUpSeconds = _warmUpSeconds;
            ToleranceMillimeters = _toleranceMillimeters;
            TexelLayout = _texelLayout;
            ValidateLod(Lod);
        }

        public ClothBakeSpec Clone()
        {
            var clone = (ClothBakeSpec)MemberwiseClone();
            clone._lod = Lod.Clone();
            return clone;
        }

        // 空なら LOD を作らないだけなので通す。
        public static void ValidateLod(MeshLodSpec lod)
        {
            if (lod == null)
            {
                throw new ArgumentNullException(nameof(lod));
            }

            if (lod.IsEmpty)
            {
                return;
            }

            try
            {
                lod.Validate();
            }
            catch (ArgumentException e)
            {
                throw new ArgumentException($"{nameof(Lod)}: {e.Message}", nameof(Lod), e);
            }

            // 頂点を並べ替えると、位置テクスチャのテクセルと頂点の番号の対応が崩れる。
            if (lod.OptimizeVertexFetch)
            {
                throw new ArgumentException(
                    $"{nameof(Lod)} must keep the vertex order of the baked mesh; turn {nameof(MeshLodSpec.OptimizeVertexFetch)} off", nameof(Lod));
            }
        }

        private static float NonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be finite and not negative");
            }

            return value;
        }
    }
}

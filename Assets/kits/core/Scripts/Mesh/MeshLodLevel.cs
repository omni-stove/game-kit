using System;
using UnityEngine;

namespace GameKit.Meshes
{
    // LOD の 1 段。元のメッシュの三角形をどこまで減らすかと、そのとき許す形の崩れ。
    [Serializable]
    public sealed class MeshLodLevel
    {
        public const float DefaultRatio = 0.5f;
        public const float DefaultMaxError = 0.01f;

        [SerializeField, Tooltip("元のメッシュに対して残す三角形の割合 (0 より大きく 1 以下)")]
        private float _ratio = DefaultRatio;

        [SerializeField, Tooltip("許す形の崩れ。メッシュの大きさを 1 とした割合 (0 以上 1 以下)。これを超えるなら割合まで減らさずに止める")]
        private float _maxError = DefaultMaxError;

        public MeshLodLevel()
        {
        }

        public MeshLodLevel(float ratio, float maxError)
        {
            Ratio = ratio;
            MaxError = maxError;
        }

        public float Ratio
        {
            get => _ratio;
            set
            {
                if (float.IsNaN(value) || value <= 0f || value > 1f)
                {
                    throw new ArgumentOutOfRangeException(nameof(Ratio), value, "must be greater than 0 and at most 1");
                }

                _ratio = value;
            }
        }

        public float MaxError
        {
            get => _maxError;
            set
            {
                if (float.IsNaN(value) || value < 0f || value > 1f)
                {
                    throw new ArgumentOutOfRangeException(nameof(MaxError), value, "must be between 0 and 1");
                }

                _maxError = value;
            }
        }

        public void Validate()
        {
            Ratio = _ratio;
            MaxError = _maxError;
        }

        public MeshLodLevel Clone()
        {
            return (MeshLodLevel)MemberwiseClone();
        }
    }
}

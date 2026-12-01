using System;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    [Serializable]
    public sealed class ClothBrushSettings
    {
        public const float DefaultRadius = 0.05f;
        public const float DefaultStrength = 0.5f;
        public const ClothBrushMode DefaultMode = ClothBrushMode.Add;
        public const float MinRadius = 0.001f;

        [SerializeField, Min(MinRadius), Tooltip("ブラシの半径 (m)")]
        private float _radius = DefaultRadius;

        [SerializeField, Range(0f, 1f), Tooltip("1 回なぞったときに、ブラシの中心で目標の重みへ寄せる割合")]
        private float _strength = DefaultStrength;

        [SerializeField, Tooltip("足すか消すか")]
        private ClothBrushMode _mode = DefaultMode;

        public float Radius
        {
            get => _radius;
            set
            {
                if (!(value >= MinRadius) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Radius), value, $"must be finite and at least {MinRadius}");
                }

                _radius = value;
            }
        }

        public float Strength
        {
            get => _strength;
            set
            {
                if (!(value >= 0f && value <= 1f))
                {
                    throw new ArgumentOutOfRangeException(nameof(Strength), value, "must be between 0 and 1");
                }

                _strength = value;
            }
        }

        public ClothBrushMode Mode
        {
            get => _mode;
            set
            {
                if (!Enum.IsDefined(typeof(ClothBrushMode), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Mode), value, "is not a brush mode");
                }

                _mode = value;
            }
        }

        // ウィンドウの状態として直列化された値は setter を通らないので、塗る前にここで見る。
        public void Validate()
        {
            Radius = _radius;
            Strength = _strength;
            Mode = _mode;
        }
    }
}

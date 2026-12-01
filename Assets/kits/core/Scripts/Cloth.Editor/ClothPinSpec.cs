using System;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    [Serializable]
    public sealed class ClothPinSpec
    {
        public const ClothPinRule DefaultRule = ClothPinRule.Height;
        public const float DefaultThreshold = 0.05f;
        public const float DefaultFalloff = 0.3f;
        public const bool DefaultFlip = false;

        [SerializeField, Tooltip("固定を塗るときに頂点を並べる物差し。Height はメッシュの上端、UvV は V の大きい側、BoneDistance は最も上の頂点を動かす骨を 0 とする")]
        private ClothPinRule _rule = DefaultRule;

        [SerializeField, Range(0f, 1f), Tooltip("物差しを 0 から 1 に均した値がこれ以下の頂点を固定する")]
        private float _threshold = DefaultThreshold;

        [SerializeField, Range(0f, 1f), Tooltip("しきい値から自由に揺れるまでの幅。0 で固定と自由がすぐに切り替わる")]
        private float _falloff = DefaultFalloff;

        [SerializeField, Tooltip("物差しの向きを逆にし、反対の端を固定する")]
        private bool _flip = DefaultFlip;

        public ClothPinRule Rule
        {
            get => _rule;
            set
            {
                if (!Enum.IsDefined(typeof(ClothPinRule), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(Rule), value, "is not a pin rule");
                }

                _rule = value;
            }
        }

        public float Threshold
        {
            get => _threshold;
            set => _threshold = UnitInterval(value, nameof(Threshold));
        }

        public float Falloff
        {
            get => _falloff;
            set => _falloff = UnitInterval(value, nameof(Falloff));
        }

        public bool Flip
        {
            get => _flip;
            set => _flip = value;
        }

        public float WeightAt(float measure)
        {
            if (measure <= _threshold)
            {
                return ClothPart.FixedWeight;
            }

            if (_falloff <= 0f)
            {
                return ClothPart.FreeWeight;
            }

            return Mathf.Clamp01((measure - _threshold) / _falloff);
        }

        // Inspector で入った値は setter を通らないので、塗る前にここで同じ範囲かを見る。
        public void Validate()
        {
            Rule = _rule;
            Threshold = _threshold;
            Falloff = _falloff;
        }

        public ClothPinSpec Clone()
        {
            return (ClothPinSpec)MemberwiseClone();
        }

        private static float UnitInterval(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be between 0 and 1");
            }

            return value;
        }
    }
}

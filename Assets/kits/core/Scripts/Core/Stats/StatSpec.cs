using System;

namespace GameKit.Core
{
    public sealed class StatSpec
    {
        public const float DefaultBaseValue = 0f;

        // JSON に無限大は書けないので、上限・下限を書かない項目を「限りなし」と読む。
        public const float DefaultMin = float.NegativeInfinity;

        public const float DefaultMax = float.PositiveInfinity;

        public StatSpec(string id, float baseValue = DefaultBaseValue, float min = DefaultMin, float max = DefaultMax)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (float.IsNaN(baseValue) || float.IsInfinity(baseValue))
            {
                throw new ArgumentOutOfRangeException(nameof(baseValue), baseValue, nameof(baseValue) + " must be finite");
            }

            if (float.IsNaN(min) || float.IsPositiveInfinity(min))
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, nameof(min) + " must be a number below infinity");
            }

            if (float.IsNaN(max) || float.IsNegativeInfinity(max))
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, nameof(max) + " must be a number above negative infinity");
            }

            if (max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, nameof(max) + " must not be below min");
            }

            // 基礎の値が範囲の外にあると、補正が無いのに最終の値が基礎と違って見えるので、読み込みで断る。
            if (baseValue < min || baseValue > max)
            {
                throw new ArgumentOutOfRangeException(nameof(baseValue), baseValue, nameof(baseValue) + " must be between min and max");
            }

            BaseValue = baseValue;
            Min = min;
            Max = max;
        }

        public string Id { get; }

        public float BaseValue { get; }

        public float Min { get; }

        public float Max { get; }

        public float Clamp(float value)
        {
            if (float.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, nameof(value) + " must be a number");
            }

            return Math.Min(Max, Math.Max(Min, value));
        }
    }
}

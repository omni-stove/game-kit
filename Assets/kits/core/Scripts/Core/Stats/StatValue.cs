using System;

namespace GameKit.Core
{
    // StatSpec は範囲と基礎値を持つ定義で、こちらは人や敵ごとに書く 1 つの値。範囲は定義を持つ側が当てるので、ここでは有限であることだけを断る。
    public sealed class StatValue
    {
        public StatValue(string statId, float value)
        {
            StatId = SpecLists.Id(statId, nameof(statId));
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, nameof(value) + " must be finite");
            }

            Value = value;
        }

        public string StatId { get; }

        public float Value { get; }
    }
}

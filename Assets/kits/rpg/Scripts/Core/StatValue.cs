using System;
using GameKit.Core;

namespace Rpg.Core
{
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

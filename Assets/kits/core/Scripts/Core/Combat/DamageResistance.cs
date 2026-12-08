using System;

namespace GameKit.Core
{
    public sealed class DamageResistance
    {
        public const float DefaultMultiplier = 1f;
        public const float DefaultReduction = 0f;

        public DamageResistance(string damageTypeId, DamageResistanceKind kind, float value, string statId = null)
        {
            DamageTypeId = SpecLists.Id(damageTypeId, nameof(damageTypeId));
            Kind = SpecGuard.Defined(kind, nameof(kind));
            if (kind == DamageResistanceKind.Multiplier)
            {
                SpecGuard.NonNegativeFinite(value, nameof(value));
            }
            else if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, nameof(value) + " must be finite");
            }

            Value = value;
            StatId = SpecGuard.ReferenceId(statId);
        }

        public string DamageTypeId { get; }

        public DamageResistanceKind Kind { get; }

        public float Value { get; }

        public string StatId { get; }

        public bool FromStat => StatId.Length > 0;

        public static float DefaultValue(DamageResistanceKind kind)
        {
            return kind == DamageResistanceKind.Multiplier ? DefaultMultiplier : DefaultReduction;
        }
    }
}

using System;

namespace GameKit.Core
{
    // 出どころ Id を持たないのは、同じアイテムでもどのスロットに着けたかで出どころが変わるため。
    public sealed class EquipmentModifierSpec
    {
        public EquipmentModifierSpec(string statId, StatModifierKind kind, float value)
        {
            StatId = SpecLists.Id(statId, nameof(statId));
            Kind = SpecGuard.Defined(kind, nameof(kind));
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, nameof(value) + " must be finite");
            }

            Value = value;
        }

        public string StatId { get; }

        public StatModifierKind Kind { get; }

        public float Value { get; }

        public StatModifier ToModifier(string sourceId)
        {
            return new StatModifier(StatId, sourceId, Kind, Value);
        }
    }
}

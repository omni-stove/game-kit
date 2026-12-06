using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class GearItemSpec
    {
        public static IReadOnlyList<EquipmentModifierSpec> DefaultModifiers { get; } = Array.AsReadOnly(Array.Empty<EquipmentModifierSpec>());

        private readonly EquipmentModifierSpec[] _modifiers;

        public GearItemSpec(string itemId, string itemKind, IReadOnlyList<EquipmentModifierSpec> modifiers = null)
        {
            ItemId = SpecGuard.LowercaseUuid(itemId, nameof(itemId));
            ItemKind = SpecLists.Id(itemKind, nameof(itemKind));
            _modifiers = CopyModifiers(modifiers ?? DefaultModifiers);
        }

        public string ItemId { get; }

        public string ItemKind { get; }

        public IReadOnlyList<EquipmentModifierSpec> Modifiers => _modifiers;

        // StatSheet は出どころ・ステータス・種類が同じ補正を置き換えるので、重ねて書くと後の 1 つしか効かない。読み込みで断って気づかせる。
        private static EquipmentModifierSpec[] CopyModifiers(IReadOnlyList<EquipmentModifierSpec> modifiers)
        {
            var copy = new EquipmentModifierSpec[modifiers.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var modifier = modifiers[i] ?? throw new ArgumentException(nameof(modifiers) + " must not contain null", nameof(modifiers));
                for (var j = 0; j < i; j++)
                {
                    if (copy[j].Kind == modifier.Kind && string.Equals(copy[j].StatId, modifier.StatId, StringComparison.Ordinal))
                    {
                        throw new ArgumentException(
                            nameof(modifiers) + " changes the stat '" + modifier.StatId + "' by " + modifier.Kind + " twice", nameof(modifiers));
                    }
                }

                copy[i] = modifier;
            }

            return copy;
        }
    }
}

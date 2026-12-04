using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class EquipmentItemSpec
    {
        public static IReadOnlyList<EquipmentModifierSpec> DefaultModifiers { get; } = Array.AsReadOnly(Array.Empty<EquipmentModifierSpec>());

        private readonly string[] _slots;
        private readonly EquipmentModifierSpec[] _modifiers;

        public EquipmentItemSpec(string itemId, IReadOnlyList<string> slots, IReadOnlyList<EquipmentModifierSpec> modifiers = null)
        {
            ItemId = SpecGuard.LowercaseUuid(itemId, nameof(itemId));
            _slots = CopySlots(slots ?? throw new ArgumentNullException(nameof(slots)));
            _modifiers = CopyModifiers(modifiers ?? DefaultModifiers);
        }

        public string ItemId { get; }

        public IReadOnlyList<string> Slots => _slots;

        public IReadOnlyList<EquipmentModifierSpec> Modifiers => _modifiers;

        public bool Fits(string slotId)
        {
            return Array.IndexOf(_slots, slotId) >= 0;
        }

        private static string[] CopySlots(IReadOnlyList<string> slots)
        {
            if (slots.Count == 0)
            {
                throw new ArgumentException("slots must name at least one slot", nameof(slots));
            }

            var copy = new string[slots.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = SpecLists.Id(slots[i], nameof(slots));
                if (!seen.Add(copy[i]))
                {
                    throw new ArgumentException("slots contains the id '" + copy[i] + "' twice", nameof(slots));
                }
            }

            return copy;
        }

        // StatSheet は出どころ・ステータス・種類が同じ補正を置き換えるので、重ねて書くと後の 1 つしか効かない。読み込みで断って気づかせる。
        private static EquipmentModifierSpec[] CopyModifiers(IReadOnlyList<EquipmentModifierSpec> modifiers)
        {
            var copy = new EquipmentModifierSpec[modifiers.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var modifier = modifiers[i] ?? throw new ArgumentException("modifiers must not contain null", nameof(modifiers));
                for (var j = 0; j < i; j++)
                {
                    if (copy[j].Kind == modifier.Kind && string.Equals(copy[j].StatId, modifier.StatId, StringComparison.Ordinal))
                    {
                        throw new ArgumentException(
                            "modifiers changes the stat '" + modifier.StatId + "' by " + modifier.Kind + " twice", nameof(modifiers));
                    }
                }

                copy[i] = modifier;
            }

            return copy;
        }
    }
}

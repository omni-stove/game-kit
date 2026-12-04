using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class EquipmentSpec
    {
        public const string DefaultSourcePrefix = "equipment:";

        // どのスロットと装備を持つかはゲームが決めるので、キットは空の一覧を既定にする。
        public static IReadOnlyList<EquipmentSlotSpec> DefaultSlots { get; } = Array.AsReadOnly(Array.Empty<EquipmentSlotSpec>());

        public static IReadOnlyList<EquipmentItemSpec> DefaultItems { get; } = Array.AsReadOnly(Array.Empty<EquipmentItemSpec>());

        public static EquipmentSpec Default { get; } = new EquipmentSpec();

        private readonly EquipmentSlotSpec[] _slots;
        private readonly EquipmentItemSpec[] _items;

        public EquipmentSpec(string sourcePrefix = DefaultSourcePrefix, IReadOnlyList<EquipmentSlotSpec> slots = null, IReadOnlyList<EquipmentItemSpec> items = null)
        {
            SourcePrefix = SpecGuard.ReferenceId(sourcePrefix);
            _slots = SpecLists.UniqueById(slots ?? DefaultSlots, s => s.Id, nameof(slots));
            _items = SpecLists.UniqueById(items ?? DefaultItems, i => i.ItemId, nameof(items));
            foreach (var item in _items)
            {
                foreach (var slotId in item.Slots)
                {
                    if (FindSlot(slotId) == null)
                    {
                        throw new ArgumentException("item " + item.ItemId + " names the unknown slot '" + slotId + "'", nameof(items));
                    }
                }
            }
        }

        // 補正の出どころ Id はこの前置きとスロットの Id をつなげて作る。強化や状態異常の出どころと重ならない前置きにする。
        public string SourcePrefix { get; }

        public IReadOnlyList<EquipmentSlotSpec> Slots => _slots;

        public IReadOnlyList<EquipmentItemSpec> Items => _items;

        public EquipmentSlotSpec FindSlot(string slotId)
        {
            return SpecLists.FindById(_slots, s => s.Id, slotId);
        }

        public EquipmentItemSpec FindItem(string itemId)
        {
            return SpecLists.FindById(_items, i => i.ItemId, itemId);
        }

        public string SourceIdOf(string slotId)
        {
            var slot = FindSlot(slotId) ?? throw new ArgumentException("no slot has the id '" + slotId + "'", nameof(slotId));
            return SourcePrefix + slot.Id;
        }
    }
}

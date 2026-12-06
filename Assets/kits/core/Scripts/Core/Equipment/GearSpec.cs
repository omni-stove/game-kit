using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class GearSpec
    {
        // 所持品とつながる装備 (EquipmentSpec) と同じ StatSheet に当てても出どころが重ならないよう、前置きを分ける。
        public const string DefaultSourcePrefix = "gear:";

        // どのスロットと装備を持つかはゲームが決めるので、キットは空の一覧を既定にする。
        public static IReadOnlyList<GearSlotSpec> DefaultSlots { get; } = Array.AsReadOnly(Array.Empty<GearSlotSpec>());

        public static IReadOnlyList<GearItemSpec> DefaultItems { get; } = Array.AsReadOnly(Array.Empty<GearItemSpec>());

        public static GearSpec Default { get; } = new GearSpec();

        private readonly GearSlotSpec[] _slots;
        private readonly GearItemSpec[] _items;

        public GearSpec(string sourcePrefix = DefaultSourcePrefix, IReadOnlyList<GearSlotSpec> slots = null, IReadOnlyList<GearItemSpec> items = null)
        {
            SourcePrefix = SpecGuard.ReferenceId(sourcePrefix);
            _slots = SpecLists.UniqueById(slots ?? DefaultSlots, s => s.Id, nameof(slots));
            _items = SpecLists.UniqueById(items ?? DefaultItems, i => i.ItemId, nameof(items));

            // どのスロットにも付けられない道具は、書いても使えないので読み込みで断る。
            foreach (var item in _items)
            {
                if (SlotsFor(item.ItemKind).Count == 0)
                {
                    throw new ArgumentException("item " + item.ItemId + " is of the kind '" + item.ItemKind + "', which no slot accepts", nameof(items));
                }
            }
        }

        public string SourcePrefix { get; }

        public IReadOnlyList<GearSlotSpec> Slots => _slots;

        public IReadOnlyList<GearItemSpec> Items => _items;

        public GearSlotSpec FindSlot(string slotId)
        {
            return SpecLists.FindById(_slots, s => s.Id, slotId);
        }

        public GearItemSpec FindItem(string itemId)
        {
            return SpecLists.FindById(_items, i => i.ItemId, itemId);
        }

        public IReadOnlyList<GearSlotSpec> SlotsFor(string itemKind)
        {
            var slots = new List<GearSlotSpec>();
            foreach (var slot in _slots)
            {
                if (slot.Accepts(itemKind))
                {
                    slots.Add(slot);
                }
            }

            return slots;
        }

        public string SourceIdOf(string slotId)
        {
            var slot = FindSlot(slotId) ?? throw new ArgumentException("no slot has the id '" + slotId + "'", nameof(slotId));
            return SourcePrefix + slot.Id;
        }
    }
}

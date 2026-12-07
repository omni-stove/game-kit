using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed class GearCatalog
    {
        private readonly IdTable<GearSlotSpec> _slots;
        private readonly IdTable<RpgGearSpec> _items;

        public static GearCatalog Empty { get; } = new GearCatalog(null, null);

        // 装備は書かなくても遊べるので、スロットも品も空の一覧を受ける。
        public GearCatalog(IReadOnlyList<GearSlotSpec> slots, IReadOnlyList<RpgGearSpec> items)
        {
            _slots = new IdTable<GearSlotSpec>(slots ?? Array.Empty<GearSlotSpec>(), s => s.Id, nameof(slots), true);
            _items = new IdTable<RpgGearSpec>(items ?? Array.Empty<RpgGearSpec>(), i => i.Id, nameof(items), true);
        }

        public IReadOnlyList<GearSlotSpec> Slots => _slots.Items;

        public IReadOnlyList<RpgGearSpec> Items => _items.Items;

        public GearSlotSpec FindSlot(string slotId)
        {
            return _slots.TryFind(slotId, out var slot) ? slot : null;
        }

        public RpgGearSpec FindItem(string itemId)
        {
            return _items.TryFind(itemId, out var item) ? item : null;
        }
    }
}

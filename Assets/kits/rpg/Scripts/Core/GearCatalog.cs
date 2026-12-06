using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed class GearCatalog
    {
        public static GearCatalog Empty { get; } = new GearCatalog(null, null);

        public GearCatalog(IReadOnlyList<GearSlotSpec> slots, IReadOnlyList<RpgGearSpec> items)
        {
            Slots = Array.AsReadOnly(SpecLists.UniqueById(slots ?? Array.Empty<GearSlotSpec>(), s => s.Id, nameof(slots)));
            Items = Array.AsReadOnly(SpecLists.UniqueById(items ?? Array.Empty<RpgGearSpec>(), i => i.Id, nameof(items)));
        }

        public IReadOnlyList<GearSlotSpec> Slots { get; }

        public IReadOnlyList<RpgGearSpec> Items { get; }

        public GearSlotSpec FindSlot(string slotId)
        {
            return SpecLists.FindById(Slots, s => s.Id, slotId);
        }

        public RpgGearSpec FindItem(string itemId)
        {
            return SpecLists.FindById(Items, i => i.Id, itemId);
        }
    }
}

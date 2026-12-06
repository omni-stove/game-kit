using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed class MenuSpec
    {
        public static MenuSpec Empty { get; } = new MenuSpec(null, null, null, null);

        public MenuSpec(
            IReadOnlyList<GearWearersSpec> wearers, IReadOnlyList<FieldItemSpec> items, IReadOnlyList<ShopSpec> shops, IReadOnlyList<InnSpec> inns)
        {
            Wearers = Unique(wearers, w => w.ItemId, nameof(wearers));
            Items = Unique(items, i => i.ItemId, nameof(items));
            Shops = Unique(shops, s => s.Id, nameof(shops));
            Inns = Unique(inns, i => i.Id, nameof(inns));
        }

        public IReadOnlyList<GearWearersSpec> Wearers { get; }

        public IReadOnlyList<FieldItemSpec> Items { get; }

        public IReadOnlyList<ShopSpec> Shops { get; }

        public IReadOnlyList<InnSpec> Inns { get; }

        public GearWearersSpec FindWearers(string gearId) => SpecLists.FindById(Wearers, w => w.ItemId, gearId);

        public FieldItemSpec FindItem(string itemId) => SpecLists.FindById(Items, i => i.ItemId, itemId);

        public ShopSpec FindShop(string shopId) => SpecLists.FindById(Shops, s => s.Id, shopId);

        public InnSpec FindInn(string innId) => SpecLists.FindById(Inns, i => i.Id, innId);

        public bool CanWear(string gearId, string memberId)
        {
            var wearers = FindWearers(gearId);
            return wearers == null || wearers.Allows(memberId);
        }

        private static ReadOnlyCollection<T> Unique<T>(IReadOnlyList<T> list, Func<T, string> idOf, string paramName)
            where T : class
        {
            return Array.AsReadOnly(SpecLists.UniqueById(list ?? Array.Empty<T>(), idOf, paramName));
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 外した装備は所持品へ戻すので、道具と同じく core の Inventory に入る小文字の UUID を Id にする。
    public sealed class RpgGearSpec
    {
        public const int DefaultPrice = 0;
        public const int DefaultMaxStack = 99;

        public RpgGearSpec(
            string id,
            string kind,
            string nameKey = null,
            string descriptionKey = null,
            string iconId = null,
            int price = DefaultPrice,
            int maxStack = DefaultMaxStack,
            IReadOnlyList<EquipmentModifierSpec> modifiers = null)
        {
            Id = SpecGuard.LowercaseUuid(id, nameof(id));
            Kind = SpecLists.Id(kind, nameof(kind));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            IconId = SpecGuard.ReferenceId(iconId);
            Price = SpecGuard.NonNegative(price, nameof(price));
            MaxStack = ItemSpec.CheckMaxStack(maxStack, nameof(maxStack));

            // 同じステータスを同じ種類で 2 度変える誤りは GearItemSpec が断るので、ここで作って引数名を付けたまま断らせる。
            Gear = new GearItemSpec(Id, Kind, modifiers);
        }

        public string Id { get; }

        public string Kind { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string IconId { get; }

        public int Price { get; }

        public int MaxStack { get; }

        public IReadOnlyList<EquipmentModifierSpec> Modifiers => Gear.Modifiers;

        public GearItemSpec Gear { get; }

        public ItemSpec ToItemSpec()
        {
            return new ItemSpec(Id, NameKey, IconId, MaxStack);
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class RpgGearJson
    {
        public const string SlotsItem = "slots";
        public const string ItemsItem = "items";

        public const string ItemKindsItem = "itemKinds";

        public const string KindItem = "kind";
        public const string PriceItem = "price";
        public const string MaxStackItem = "maxStack";
        public const string ModifiersItem = "modifiers";

        public const string ModifierKindItem = "kind";

        private const string _kind = "rpg gear JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SlotsItem, ItemsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> SlotItemNames { get; } = new[] { ContentJsonParts.IdItem, ItemKindsItem, ContentJsonParts.NameKeyItem };

        public static IReadOnlyList<string> GearItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, KindItem, ContentJsonParts.NameKeyItem, ContentJsonParts.DescriptionKeyItem, ContentJsonParts.IconIdItem,
            PriceItem, MaxStackItem, ModifiersItem,
        };

        public static IReadOnlyList<string> ModifierItemNames { get; } = new[] { ContentJsonParts.StatIdItem, ModifierKindItem, ContentJsonParts.ValueItem };

        public static GearCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var slots = SpecJsonReader.ReadUniqueList(fields, SlotsItem, SlotItemNames, ReadSlot, s => s.Id, "slot", MissingList.Empty);
                var items = SpecJsonReader.ReadUniqueList(fields, ItemsItem, GearItemNames, ReadGear, g => g.Id, "gear item", MissingList.Empty);
                return new GearCatalog(slots, items);
            });
        }

        private static GearSlotSpec ReadSlot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem);
            entry.Require(ItemKindsItem);
            var itemKinds = SpecJsonReader.ReadStrings(entry, ItemKindsItem);
            var nameKey = entry.ReadString(ContentJsonParts.NameKeyItem, null);
            return new GearSlotSpec(id, itemKinds, nameKey);
        }

        private static RpgGearSpec ReadGear(ServerDataJson.Fields entry)
        {
            return new RpgGearSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                SpecJsonReader.RequireText(entry, KindItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.DescriptionKeyItem, null),
                entry.ReadString(ContentJsonParts.IconIdItem, null),
                entry.ReadInt(PriceItem, RpgGearSpec.DefaultPrice),
                entry.ReadInt(MaxStackItem, RpgGearSpec.DefaultMaxStack),
                SpecJsonReader.ReadList(entry, ModifiersItem, ModifierItemNames, ReadModifier));
        }

        private static EquipmentModifierSpec ReadModifier(ServerDataJson.Fields entry)
        {
            var statId = SpecJsonReader.RequireText(entry, ContentJsonParts.StatIdItem);
            var kind = entry.ToEnum<StatModifierKind>(entry.ItemPath(ModifierKindItem), entry.Require(ModifierKindItem));
            var value = entry.ToFloat(entry.ItemPath(ContentJsonParts.ValueItem), entry.Require(ContentJsonParts.ValueItem));
            return new EquipmentModifierSpec(statId, kind, value);
        }
    }
}

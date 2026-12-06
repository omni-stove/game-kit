using System.Collections.Generic;

namespace GameKit.Core
{
    public static class GearJson
    {
        public const string ResourcePath = "Tuning/gear";

        public const string SourcePrefixItem = "sourcePrefix";
        public const string SlotsItem = "slots";
        public const string ItemsItem = "items";

        public const string IdItem = "id";
        public const string ItemKindsItem = "itemKinds";
        public const string NameKeyItem = "nameKey";

        public const string ItemIdItem = "itemId";
        public const string ItemKindItem = "itemKind";
        public const string ModifiersItem = "modifiers";

        public const string StatIdItem = "statId";
        public const string KindItem = "kind";
        public const string ValueItem = "value";

        private const string _kind = "gear JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { SourcePrefixItem, SlotsItem, ItemsItem };

        public static IReadOnlyList<string> SlotItemNames { get; } = new[] { IdItem, ItemKindsItem, NameKeyItem };

        public static IReadOnlyList<string> GearItemNames { get; } = new[] { ItemIdItem, ItemKindItem, ModifiersItem };

        public static IReadOnlyList<string> ModifierItemNames { get; } = new[] { StatIdItem, KindItem, ValueItem };

        public static GearSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var sourcePrefix = fields.ReadString(SourcePrefixItem, GearSpec.DefaultSourcePrefix);
                var slots = SpecJsonReader.ReadList(fields, SlotsItem, SlotItemNames, ReadSlot);
                var items = SpecJsonReader.ReadList(fields, ItemsItem, GearItemNames, ReadItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new GearSpec(sourcePrefix, slots, items));
            });
        }

        private static GearSlotSpec ReadSlot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            entry.Require(ItemKindsItem);
            var itemKinds = SpecJsonReader.ReadStrings(entry, ItemKindsItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            return new GearSlotSpec(id, itemKinds, nameKey);
        }

        private static GearItemSpec ReadItem(ServerDataJson.Fields entry)
        {
            var itemId = SpecJsonReader.RequireText(entry, ItemIdItem);
            var itemKind = SpecJsonReader.RequireText(entry, ItemKindItem);
            var modifiers = SpecJsonReader.ReadList(entry, ModifiersItem, ModifierItemNames, ReadModifier);
            return new GearItemSpec(itemId, itemKind, modifiers);
        }

        private static EquipmentModifierSpec ReadModifier(ServerDataJson.Fields entry)
        {
            var statId = SpecJsonReader.RequireText(entry, StatIdItem);
            var kind = entry.ToEnum<StatModifierKind>(entry.ItemPath(KindItem), entry.Require(KindItem));
            var value = entry.ToFloat(entry.ItemPath(ValueItem), entry.Require(ValueItem));
            return new EquipmentModifierSpec(statId, kind, value);
        }
    }
}

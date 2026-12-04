using System.Collections.Generic;

namespace GameKit.Core
{
    public static class EquipmentJson
    {
        public const string ResourcePath = "Tuning/equipment";

        public const string SourcePrefixItem = "sourcePrefix";
        public const string SlotsItem = "slots";
        public const string ItemsItem = "items";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";

        public const string ItemIdItem = "itemId";
        public const string ModifiersItem = "modifiers";

        public const string StatIdItem = "statId";
        public const string KindItem = "kind";
        public const string ValueItem = "value";

        private const string _kind = "equipment JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { SourcePrefixItem, SlotsItem, ItemsItem };

        public static IReadOnlyList<string> SlotItemNames { get; } = new[] { IdItem, NameKeyItem };

        public static IReadOnlyList<string> EquipmentItemNames { get; } = new[] { ItemIdItem, SlotsItem, ModifiersItem };

        public static IReadOnlyList<string> ModifierItemNames { get; } = new[] { StatIdItem, KindItem, ValueItem };

        public static EquipmentSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var sourcePrefix = fields.ReadString(SourcePrefixItem, EquipmentSpec.DefaultSourcePrefix);
                var slots = SpecJsonReader.ReadList(fields, SlotsItem, SlotItemNames, ReadSlot);
                var items = SpecJsonReader.ReadList(fields, ItemsItem, EquipmentItemNames, ReadItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new EquipmentSpec(sourcePrefix, slots, items));
            });
        }

        private static EquipmentSlotSpec ReadSlot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            return new EquipmentSlotSpec(id, nameKey);
        }

        private static EquipmentItemSpec ReadItem(ServerDataJson.Fields entry)
        {
            var itemId = SpecJsonReader.RequireText(entry, ItemIdItem);
            entry.Require(SlotsItem);
            var slots = SpecJsonReader.ReadStrings(entry, SlotsItem);
            var modifiers = SpecJsonReader.ReadList(entry, ModifiersItem, ModifierItemNames, ReadModifier);
            return new EquipmentItemSpec(itemId, slots, modifiers);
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

using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 内容の JSON の読み手に共通する項目の読み方。
    public static class ContentJsonParts
    {
        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string DescriptionKeyItem = "descriptionKey";
        public const string VisualIdItem = "visualId";
        public const string IconIdItem = "iconId";

        public const string StatIdItem = "statId";
        public const string ValueItem = "value";

        public const string SlotIdItem = "slotId";
        public const string ItemIdItem = "itemId";
        public const string CountItem = "count";

        public static IReadOnlyList<string> StatItemNames { get; } = new[] { StatIdItem, ValueItem };

        public static IReadOnlyList<string> EquippedItemNames { get; } = new[] { SlotIdItem, ItemIdItem };

        public static IReadOnlyList<string> ItemCountNames { get; } = new[] { ItemIdItem, CountItem };

        public static List<StatValue> ReadStats(ServerDataJson.Fields fields, string arrayName)
        {
            return SpecJsonReader.ReadList(fields, arrayName, StatItemNames, entry => new StatValue(
                SpecJsonReader.RequireText(entry, StatIdItem),
                entry.ToFloat(entry.ItemPath(ValueItem), entry.Require(ValueItem))));
        }

        public static List<EquippedItem> ReadEquipped(ServerDataJson.Fields fields, string arrayName)
        {
            return SpecJsonReader.ReadList(fields, arrayName, EquippedItemNames, entry => new EquippedItem(
                SpecJsonReader.RequireText(entry, SlotIdItem),
                SpecJsonReader.RequireText(entry, ItemIdItem)));
        }

        public static List<ItemCount> ReadItemCounts(ServerDataJson.Fields fields, string arrayName)
        {
            return SpecJsonReader.ReadList(fields, arrayName, ItemCountNames, entry => new ItemCount(
                SpecJsonReader.RequireText(entry, ItemIdItem),
                entry.ToInt(entry.ItemPath(CountItem), entry.Require(CountItem))));
        }
    }
}

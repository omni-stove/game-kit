using System;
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

        // 一覧を書かなければ「無し」と読む。内容は既定の中身を持たず、書いたものだけがゲームに出るため。
        public static IReadOnlyList<T> ReadEntries<T>(
            ServerDataJson.Fields fields, string arrayName, IReadOnlyList<string> known, Func<ServerDataJson.Fields, T> read, Func<T, string> idOf, string what)
        {
            var list = SpecJsonReader.ReadList(fields, arrayName, known, read) ?? new List<T>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                var id = idOf(list[i]);
                if (!ids.Add(id))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + IdItem, "id '" + id + "' is used by more than one " + what);
                }
            }

            return list;
        }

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

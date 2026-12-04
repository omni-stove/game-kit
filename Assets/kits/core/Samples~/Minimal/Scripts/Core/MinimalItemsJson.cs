using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public static class MinimalItemsJson
    {
        public const string ItemsItem = "items";
        public const string StartingItem = "starting";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string MaxStackItem = "maxStack";

        public const string ItemIdItem = "itemId";
        public const string CountItem = "count";

        public const int DefaultStartingCount = 1;

        private const string _kind = "minimal items JSON";

        // 項目名は MinimalItems・ItemSpec の引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { ItemsItem, StartingItem };

        public static IReadOnlyList<string> ItemEntryNames { get; } = new[] { IdItem, NameKeyItem, MaxStackItem };

        public static IReadOnlyList<string> StartingEntryNames { get; } = new[] { ItemIdItem, CountItem };

        public static MinimalItems Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var items = SpecJsonReader.ReadList(fields, ItemsItem, ItemEntryNames, ReadItem);
                var starting = SpecJsonReader.ReadList(fields, StartingItem, StartingEntryNames, ReadStarting);
                return SpecJsonReader.Build(fields, ItemNames, () => new MinimalItems(items, starting));
            });
        }

        private static ItemSpec ReadItem(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var maxStack = entry.ReadInt(MaxStackItem, ItemSpec.DefaultMaxStack);
            return new ItemSpec(id, nameKey, maxStack: maxStack);
        }

        private static ItemCount ReadStarting(ServerDataJson.Fields entry)
        {
            var itemId = SpecGuard.LowercaseUuid(SpecJsonReader.RequireText(entry, ItemIdItem), ItemIdItem);
            var count = entry.ReadInt(CountItem, DefaultStartingCount);
            return new ItemCount(itemId, count);
        }
    }
}

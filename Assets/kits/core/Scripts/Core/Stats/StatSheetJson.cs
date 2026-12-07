using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class StatSheetJson
    {
        public const string ResourcePath = "Tuning/stats";

        public const string OrderItem = "order";
        public const string StatsItem = "stats";

        public const string IdItem = "id";
        public const string BaseValueItem = "baseValue";
        public const string MinItem = "min";
        public const string MaxItem = "max";

        private const string _kind = "stat JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { OrderItem, StatsItem };

        public static IReadOnlyList<string> StatItemNames { get; } = new[] { IdItem, BaseValueItem, MinItem, MaxItem };

        public static StatSheetSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, ReadFields);
        }

        // 書かなければ fallback を返す。ジャンルの調整値の JSON が、基礎のステータスを自分のファイルの 1 項目として持てるようにするため。
        public static StatSheetSpec Read(ServerDataJson.Fields parent, string name, StatSheetSpec fallback)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var fields = parent.Object(name, ItemNames);
            return fields == null ? fallback : ReadFields(fields);
        }

        private static StatSheetSpec ReadFields(ServerDataJson.Fields fields)
        {
            var order = fields.ReadEnumArray(OrderItem, StatSheetSpec.DefaultOrder);
            var stats = SpecJsonReader.ReadList(fields, StatsItem, StatItemNames, ReadStat);
            return SpecJsonReader.Build(fields, ItemNames, () => new StatSheetSpec(order, stats));
        }

        private static StatSpec ReadStat(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var baseValue = entry.ReadFloat(BaseValueItem, StatSpec.DefaultBaseValue);
            var min = entry.ReadFloat(MinItem, StatSpec.DefaultMin);
            var max = entry.ReadFloat(MaxItem, StatSpec.DefaultMax);
            return new StatSpec(id, baseValue, min, max);
        }
    }
}

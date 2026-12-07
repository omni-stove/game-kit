using System.Collections.Generic;

namespace GameKit.Core
{
    public static class GridMinimapJson
    {
        public const string ResourcePath = "Tuning/grid-minimap";

        public const string SizeItem = "size";
        public const string MarginItem = "margin";

        private const string _kind = "grid minimap JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            SizeItem,
            MarginItem,
        };

        public static GridMinimapSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var size = fields.ReadFloat(SizeItem, GridMinimapSpec.DefaultSize);
                var margin = fields.ReadFloat(MarginItem, GridMinimapSpec.DefaultMargin);
                return SpecJsonReader.Build(fields, ItemNames, () => new GridMinimapSpec(size, margin));
            });
        }
    }
}

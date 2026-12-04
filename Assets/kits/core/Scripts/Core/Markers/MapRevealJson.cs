using System.Collections.Generic;

namespace GameKit.Core
{
    public static class MapRevealJson
    {
        public const string ResourcePath = "Tuning/map-reveal";

        public const string CellSizeItem = "cellSize";
        public const string RevealRadiusItem = "revealRadius";
        public const string OriginXItem = "originX";
        public const string OriginZItem = "originZ";
        public const string ColumnsItem = "columns";
        public const string RowsItem = "rows";

        private const string _kind = "map reveal JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            CellSizeItem,
            RevealRadiusItem,
            OriginXItem,
            OriginZItem,
            ColumnsItem,
            RowsItem,
        };

        public static MapRevealSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var cellSize = fields.ReadFloat(CellSizeItem, MapRevealSpec.DefaultCellSize);
                var revealRadius = fields.ReadFloat(RevealRadiusItem, MapRevealSpec.DefaultRevealRadius);
                var originX = fields.ReadFloat(OriginXItem, MapRevealSpec.DefaultOriginX);
                var originZ = fields.ReadFloat(OriginZItem, MapRevealSpec.DefaultOriginZ);
                var columns = fields.ReadInt(ColumnsItem, MapRevealSpec.DefaultColumns);
                var rows = fields.ReadInt(RowsItem, MapRevealSpec.DefaultRows);
                return SpecJsonReader.Build(fields, ItemNames, () => new MapRevealSpec(cellSize, revealRadius, originX, originZ, columns, rows));
            });
        }
    }
}

using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CrowdJson
    {
        public const string ResourcePath = "Tuning/crowd";

        public const string CellSizeItem = "cellSize";
        public const string OriginXItem = "originX";
        public const string OriginZItem = "originZ";
        public const string ColumnsItem = "columns";
        public const string RowsItem = "rows";
        public const string MaxFlowFieldsItem = "maxFlowFields";
        public const string SightRadiusItem = "sightRadius";
        public const string EyeHeightItem = "eyeHeight";
        public const string NeighborCellSizeItem = "neighborCellSize";
        public const string MaxUnitsItem = "maxUnits";
        public const string SeparationRadiusItem = "separationRadius";
        public const string SeparationStrengthItem = "separationStrength";
        public const string MaxNeighborsItem = "maxNeighbors";
        public const string MaxFlowFieldBuildsPerUpdateItem = "maxFlowFieldBuildsPerUpdate";
        public const string MaxSightLooksPerUpdateItem = "maxSightLooksPerUpdate";

        private const string _kind = "crowd JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            CellSizeItem, OriginXItem, OriginZItem, ColumnsItem, RowsItem, MaxFlowFieldsItem, SightRadiusItem, EyeHeightItem,
            NeighborCellSizeItem, MaxUnitsItem, SeparationRadiusItem, SeparationStrengthItem, MaxNeighborsItem,
            MaxFlowFieldBuildsPerUpdateItem, MaxSightLooksPerUpdateItem,
        };

        public static CrowdSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var cellSize = fields.ReadFloat(CellSizeItem, CrowdSpec.DefaultCellSize);
                var originX = fields.ReadFloat(OriginXItem, CrowdSpec.DefaultOriginX);
                var originZ = fields.ReadFloat(OriginZItem, CrowdSpec.DefaultOriginZ);
                var columns = fields.ReadInt(ColumnsItem, CrowdSpec.DefaultColumns);
                var rows = fields.ReadInt(RowsItem, CrowdSpec.DefaultRows);
                var maxFlowFields = fields.ReadInt(MaxFlowFieldsItem, CrowdSpec.DefaultMaxFlowFields);
                var sightRadius = fields.ReadFloat(SightRadiusItem, CrowdSpec.DefaultSightRadius);
                var eyeHeight = fields.ReadFloat(EyeHeightItem, CrowdSpec.DefaultEyeHeight);
                var neighborCellSize = fields.ReadFloat(NeighborCellSizeItem, CrowdSpec.DefaultNeighborCellSize);
                var maxUnits = fields.ReadInt(MaxUnitsItem, CrowdSpec.DefaultMaxUnits);
                var separationRadius = fields.ReadFloat(SeparationRadiusItem, CrowdSpec.DefaultSeparationRadius);
                var separationStrength = fields.ReadFloat(SeparationStrengthItem, CrowdSpec.DefaultSeparationStrength);
                var maxNeighbors = fields.ReadInt(MaxNeighborsItem, CrowdSpec.DefaultMaxNeighbors);
                var maxFlowFieldBuilds = fields.ReadInt(MaxFlowFieldBuildsPerUpdateItem, CrowdSpec.DefaultMaxFlowFieldBuildsPerUpdate);
                var maxSightLooks = fields.ReadInt(MaxSightLooksPerUpdateItem, CrowdSpec.DefaultMaxSightLooksPerUpdate);
                return SpecJsonReader.Build(fields, ItemNames, () => new CrowdSpec(
                    cellSize, originX, originZ, columns, rows, maxFlowFields, sightRadius, eyeHeight,
                    neighborCellSize, maxUnits, separationRadius, separationStrength, maxNeighbors,
                    maxFlowFieldBuilds, maxSightLooks));
            });
        }
    }
}

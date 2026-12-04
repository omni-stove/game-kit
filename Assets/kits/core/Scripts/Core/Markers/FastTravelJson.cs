using System.Collections.Generic;

namespace GameKit.Core
{
    public static class FastTravelJson
    {
        public const string ResourcePath = "Tuning/fast-travel";

        public const string PointsItem = "points";
        public const string DiscoverRadiusItem = "discoverRadius";

        public const string IdItem = "id";
        public const string PositionItem = "position";
        public const string HeadingDegreesItem = "headingDegrees";
        public const string NameKeyItem = "nameKey";
        public const string DiscoveredAtStartItem = "discoveredAtStart";

        private const string _kind = "fast travel JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { PointsItem, DiscoverRadiusItem };

        public static IReadOnlyList<string> PointItemNames { get; } = new[]
        {
            IdItem,
            PositionItem,
            HeadingDegreesItem,
            NameKeyItem,
            DiscoveredAtStartItem,
        };

        public static FastTravelSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var points = SpecJsonReader.ReadList(fields, PointsItem, PointItemNames, ReadPoint);
                var discoverRadius = fields.ReadFloat(DiscoverRadiusItem, FastTravelSpec.DefaultDiscoverRadius);
                return SpecJsonReader.Build(fields, ItemNames, () => new FastTravelSpec(points, discoverRadius));
            });
        }

        private static FastTravelPoint ReadPoint(ServerDataJson.Fields entry)
        {
            return new FastTravelPoint(
                SpecJsonReader.RequireText(entry, IdItem),
                entry.ReadVector3(PositionItem),
                entry.ReadFloat(HeadingDegreesItem, 0f),
                entry.ReadString(NameKeyItem, null),
                entry.ReadBool(DiscoveredAtStartItem, false));
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;

namespace RailShooter.Core
{
    public static class PathJson
    {
        public const string ResourcePath = "RailShooter/paths";

        public const string PathsItem = "paths";

        public const string IdItem = "id";
        public const string PointsItem = "points";
        public const string SpeedsItem = "speeds";

        private const string _kind = "railshooter paths JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { PathsItem };

        public static IReadOnlyList<string> PathItemNames { get; } = new[] { IdItem, PointsItem, SpeedsItem };

        // 道筋は Id で引く中身なので、書かなければ空の一覧と読み、引こうとした Id が無いことを Find が断る。
        public static PathCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var paths = SpecJsonReader.ReadUniqueList(fields, PathsItem, IdItem, PathItemNames, ReadPath, path => path.Id, "path", MissingList.Empty);
                return SpecJsonReader.Build(fields, ItemNames, () => new PathCatalog(paths));
            });
        }

        private static RailPath ReadPath(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(PointsItem);
            fields.Require(SpeedsItem);

            var points = fields.ReadVector3List(PointsItem);
            var speedNodes = fields.Array(SpeedsItem);
            var speeds = new List<float>(speedNodes.Count);
            for (var i = 0; i < speedNodes.Count; i++)
            {
                speeds.Add(fields.ToFloat(fields.ElementPath(SpeedsItem, i), speedNodes[i]));
            }

            return new RailPath(id, points, speeds);
        }
    }
}

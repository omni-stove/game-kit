using System;
using System.Collections.Generic;
using System.Numerics;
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
                var paths = SpecJsonReader.ReadList(fields, PathsItem, PathItemNames, ReadPath) ?? new List<RailPath>();

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < paths.Count; i++)
                {
                    if (!ids.Add(paths[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(PathsItem, i) + "." + IdItem, "id '" + paths[i].Id + "' is used by more than one path");
                    }
                }

                return SpecJsonReader.Build(fields, ItemNames, () => new PathCatalog(paths));
            });
        }

        private static RailPath ReadPath(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(PointsItem);
            fields.Require(SpeedsItem);

            var pointNodes = fields.Array(PointsItem);
            var points = new List<Vector3>(pointNodes.Count);
            for (var i = 0; i < pointNodes.Count; i++)
            {
                points.Add(ToPoint(fields, fields.ElementPath(PointsItem, i), pointNodes[i]));
            }

            var speedNodes = fields.Array(SpeedsItem);
            var speeds = new List<float>(speedNodes.Count);
            for (var i = 0; i < speedNodes.Count; i++)
            {
                speeds.Add(fields.ToFloat(fields.ElementPath(SpeedsItem, i), speedNodes[i]));
            }

            return new RailPath(id, points, speeds);
        }

        private static Vector3 ToPoint(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 3)
            {
                throw fields.Invalid(item, node, "must be an array of 3 numbers (x, y, z), but is " + node.Describe());
            }

            return new Vector3(
                fields.ToFloat(item + "[0]", node.Elements[0]),
                fields.ToFloat(item + "[1]", node.Elements[1]),
                fields.ToFloat(item + "[2]", node.Elements[2]));
        }
    }
}

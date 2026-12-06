using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Arena.Core
{
    public static class StageJson
    {
        public const string StagesItem = "stages";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string WidthItem = "width";
        public const string DepthItem = "depth";
        public const string WallHeightItem = "wallHeight";
        public const string WallThicknessItem = "wallThickness";
        public const string SpawnsItem = "spawns";
        public const string ObstaclesItem = "obstacles";

        public const string CenterItem = "center";
        public const string SizeItem = "size";

        private const string _kind = "arena stages JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { StagesItem };

        public static IReadOnlyList<string> StageItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, WidthItem, DepthItem, WallHeightItem, WallThicknessItem, SpawnsItem, ObstaclesItem,
        };

        public static IReadOnlyList<string> ObstacleItemNames { get; } = new[] { CenterItem, SizeItem };

        // stages を書かなければ既定のステージを使う。他の一覧と違い空の配列を断るのは、ステージが無いと試合を始められないため。
        public static IReadOnlyList<StageSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read<IReadOnlyList<StageSpec>>(text, sourceName, _kind, ItemNames, fields =>
            {
                var stages = SpecJsonReader.ReadList(fields, StagesItem, StageItemNames, ReadStage);
                if (stages == null)
                {
                    return StageSpec.Defaults;
                }

                if (stages.Count == 0)
                {
                    throw fields.Rejected(fields.ItemPath(StagesItem), "a match needs at least one stage; leave " + StagesItem + " out to use the built-in stages");
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < stages.Count; i++)
                {
                    if (!ids.Add(stages[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(StagesItem, i) + "." + IdItem, "id '" + stages[i].Id + "' is used by more than one stage");
                    }
                }

                return stages;
            });
        }

        private static StageSpec ReadStage(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(WidthItem);
            fields.Require(DepthItem);
            fields.Require(SpawnsItem);
            var spawns = ReadSpawns(fields);
            var obstacles = SpecJsonReader.ReadList(fields, ObstaclesItem, ObstacleItemNames, ReadObstacle);
            return new StageSpec(
                id,
                fields.ReadString(NameKeyItem, null),
                fields.ReadFloat(WidthItem, 0f),
                fields.ReadFloat(DepthItem, 0f),
                spawns,
                obstacles,
                fields.ReadFloat(WallHeightItem, StageSpec.DefaultWallHeight),
                fields.ReadFloat(WallThicknessItem, StageSpec.DefaultWallThickness));
        }

        private static List<Vector2> ReadSpawns(ServerDataJson.Fields fields)
        {
            var nodes = fields.Array(SpawnsItem);
            var spawns = new List<Vector2>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                var item = fields.ElementPath(SpawnsItem, i);
                var node = nodes[i];
                if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 2)
                {
                    throw fields.Invalid(item, node, "must be an array of 2 numbers (x, z), but is " + node.Describe());
                }

                spawns.Add(new Vector2(fields.ToFloat(item + "[0]", node.Elements[0]), fields.ToFloat(item + "[1]", node.Elements[1])));
            }

            return spawns;
        }

        private static StageBox ReadObstacle(ServerDataJson.Fields fields)
        {
            return new StageBox(fields.ReadVector3(CenterItem), fields.ReadVector3(SizeItem));
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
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
        public const string SpawnTeamsItem = "spawnTeams";
        public const string ObstaclesItem = "obstacles";

        public const string CenterItem = "center";
        public const string SizeItem = "size";

        // 出る位置は床の上の点なので、誤りの文には y でなく z と示す。
        public const string SpawnAxes = "x, z";

        private const string _kind = "arena stages JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { StagesItem };

        public static IReadOnlyList<string> StageItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, WidthItem, DepthItem, WallHeightItem, WallThicknessItem, SpawnsItem, SpawnTeamsItem, ObstaclesItem,
        };

        public static IReadOnlyList<string> ObstacleItemNames { get; } = new[] { CenterItem, SizeItem };

        // stages を書かなければ既定のステージを使う。他の一覧と違い空の配列を断るのは、ステージが無いと試合を始められないため。
        public static IReadOnlyList<StageSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read<IReadOnlyList<StageSpec>>(text, sourceName, _kind, ItemNames, fields =>
            {
                var stages = SpecJsonReader.ReadUniqueList(
                    fields, StagesItem, IdItem, StageItemNames, ReadStage, stage => stage.Id, "stage", MissingList.UseDefault);
                if (stages == null)
                {
                    return StageSpec.Defaults;
                }

                if (stages.Count == 0)
                {
                    throw fields.Rejected(fields.ItemPath(StagesItem), "a match needs at least one stage; leave " + StagesItem + " out to use the built-in stages");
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
            var spawns = fields.ReadVector2List(SpawnsItem, SpawnAxes);
            var spawnTeams = fields.ReadEnumArray<Team>(SpawnTeamsItem, null);
            var obstacles = SpecJsonReader.ReadList(fields, ObstaclesItem, ObstacleItemNames, ReadObstacle);
            return new StageSpec(
                id,
                fields.ReadString(NameKeyItem, null),
                fields.ReadFloat(WidthItem, 0f),
                fields.ReadFloat(DepthItem, 0f),
                spawns,
                obstacles,
                fields.ReadFloat(WallHeightItem, StageSpec.DefaultWallHeight),
                fields.ReadFloat(WallThicknessItem, StageSpec.DefaultWallThickness),
                spawnTeams);
        }

        private static StageBox ReadObstacle(ServerDataJson.Fields fields)
        {
            return new StageBox(fields.ReadVector3(CenterItem), fields.ReadVector3(SizeItem));
        }
    }
}

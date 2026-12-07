using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    public static class StageJson
    {
        public const string ResourcePath = "RailShooter/stages";

        public const string StagesItem = "stages";

        public const string IdItem = "id";
        public const string PathIdItem = "pathId";
        public const string BossIdItem = "bossId";
        public const string SpawnsItem = "spawns";
        public const string RingsItem = "rings";

        public const string AtItem = "at";
        public const string EnemyIdItem = "enemyId";
        public const string AheadItem = "ahead";
        public const string OffsetItem = "offset";

        private const string _kind = "railshooter stages JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { StagesItem };

        public static IReadOnlyList<string> StageItemNames { get; } = new[] { IdItem, PathIdItem, BossIdItem, SpawnsItem, RingsItem };

        public static IReadOnlyList<string> SpawnItemNames { get; } = new[] { AtItem, EnemyIdItem, AheadItem, OffsetItem };

        public static IReadOnlyList<string> RingItemNames { get; } = new[] { AtItem, OffsetItem };

        // ステージは Id で引く中身なので、書かなければ空の一覧と読み、引こうとした Id が無いことを Find が断る。
        public static StageCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var stages = SpecJsonReader.ReadUniqueList(fields, StagesItem, IdItem, StageItemNames, ReadStage, stage => stage.Id, "stage", MissingList.Empty);
                return SpecJsonReader.Build(fields, ItemNames, () => new StageCatalog(stages));
            });
        }

        private static StageSpec ReadStage(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var pathId = SpecJsonReader.RequireText(fields, PathIdItem);
            var spawns = SpecJsonReader.ReadList(fields, SpawnsItem, SpawnItemNames, ReadSpawn) ?? new List<SpawnSpec>();
            var rings = SpecJsonReader.ReadList(fields, RingsItem, RingItemNames, ReadRing) ?? new List<RingSpec>();
            return new StageSpec(id, pathId, spawns, rings, fields.ReadString(BossIdItem, null));
        }

        private static SpawnSpec ReadSpawn(ServerDataJson.Fields fields)
        {
            var at = fields.ToFloat(fields.ItemPath(AtItem), fields.Require(AtItem));
            return new SpawnSpec(
                at,
                SpecJsonReader.RequireText(fields, EnemyIdItem),
                fields.ReadFloat(AheadItem, SpawnSpec.DefaultAhead),
                ReadOffset(fields));
        }

        private static RingSpec ReadRing(ServerDataJson.Fields fields)
        {
            var at = fields.ToFloat(fields.ItemPath(AtItem), fields.Require(AtItem));
            return new RingSpec(at, ReadOffset(fields));
        }

        // 書かなければ道筋の真ん中 (0, 0) と読む。
        private static Vector2 ReadOffset(ServerDataJson.Fields fields)
        {
            return fields.ReadVector2(OffsetItem) ?? Vector2.Zero;
        }
    }
}

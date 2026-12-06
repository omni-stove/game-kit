using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    public static class StageJson
    {
        public const string ResourcePath = "Shmup/stage";

        public const string SpawnsItem = "spawns";
        public const string BossItem = "boss";

        public const string AtItem = "at";
        public const string EnemyIdItem = "enemyId";
        public const string PathItem = "path";

        private const string _kind = "shmup stage JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SpawnsItem, BossItem };

        public static IReadOnlyList<string> SpawnItemNames { get; } = new[] { AtItem, EnemyIdItem, PathItem };

        // spawns を書かなければボスだけのステージと読む。ボスは倒せば勝ちになる相手なので、書かなければ勝てないステージになるため断る。
        public static StageSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var spawns = SpecJsonReader.ReadList(fields, SpawnsItem, SpawnItemNames, entry => ReadSpawn(entry, 2)) ?? new List<SpawnSpec>();
                fields.Require(BossItem);
                var bossFields = fields.Object(BossItem, SpawnItemNames);
                var boss = SpecJsonReader.Build(bossFields, SpawnItemNames, () => ReadSpawn(bossFields, 1));
                return SpecJsonReader.Build(fields, ItemNames, () => new StageSpec(spawns, boss));
            });
        }

        private static SpawnSpec ReadSpawn(ServerDataJson.Fields fields, int minPoints)
        {
            fields.Require(PathItem);
            var path = JsonParts.ReadPoints(fields, PathItem);
            if (path.Count < minPoints)
            {
                throw fields.Rejected(
                    fields.ItemPath(PathItem),
                    minPoints == 1 ? "the path needs at least one point" : "the path needs at least two points; an enemy on the way leaves at the end of its path");
            }

            return new SpawnSpec(fields.ReadFloat(AtItem, 0f), SpecJsonReader.RequireText(fields, EnemyIdItem), path);
        }
    }
}

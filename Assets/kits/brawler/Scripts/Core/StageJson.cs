using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    public static class StageJson
    {
        public const string LivesItem = "lives";
        public const string ItemsItem = "items";
        public const string StagesItem = "stages";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string HealItem = "heal";
        public const string ScoreItem = "score";

        public const string LeftItem = "left";
        public const string PlayerXItem = "playerX";
        public const string PlayerZItem = "playerZ";
        public const string SectionsItem = "sections";

        public const string RightItem = "right";
        public const string WavesItem = "waves";
        public const string PropsItem = "props";

        public const string EnemiesItem = "enemies";

        public const string EnemyItem = "enemy";
        public const string XItem = "x";
        public const string ZItem = "z";
        public const string BossItem = "boss";

        public const string HealthItem = "health";
        public const string DropItem = "drop";

        // ステージ → 区画 → 波 → 敵 と入れ子になり、既定の深さ (8) では敵の位置まで届かないため。
        public const int MaxDepth = 10;

        private const string _kind = "brawler stages JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { LivesItem, ItemsItem, StagesItem };

        public static IReadOnlyList<string> ItemItemNames { get; } = new[] { IdItem, HealItem, ScoreItem, NameKeyItem };

        public static IReadOnlyList<string> StageItemNames { get; } = new[] { IdItem, NameKeyItem, LeftItem, PlayerXItem, PlayerZItem, SectionsItem };

        public static IReadOnlyList<string> SectionItemNames { get; } = new[] { IdItem, RightItem, WavesItem, PropsItem };

        public static IReadOnlyList<string> WaveItemNames { get; } = new[] { EnemiesItem };

        public static IReadOnlyList<string> SpawnItemNames { get; } = new[] { EnemyItem, XItem, ZItem, BossItem };

        public static IReadOnlyList<string> PropItemNames { get; } = new[] { XItem, ZItem, HealthItem, DropItem };

        // stages や items を書かなければ既定のものを使う。
        public static StageCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, MaxDepth, ItemNames, fields =>
            {
                var items = SpecJsonReader.ReadList(fields, ItemsItem, ItemItemNames, ReadItem);
                var stages = SpecJsonReader.ReadList(fields, StagesItem, StageItemNames, ReadStage);
                return SpecJsonReader.Build(fields, ItemNames, () => new StageCatalog(
                    stages ?? (IReadOnlyList<StageSpec>)StageCatalog.Default.Stages,
                    items ?? (IReadOnlyList<ItemSpec>)StageCatalog.Default.Items,
                    fields.ReadInt(LivesItem, StageCatalog.DefaultLives)));
            });
        }

        // ステージの誤りで遊べなくならないよう、読めなければ既定のステージで続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static StageCatalog Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (text == null)
            {
                problems.Add(Log.SourceMissing(sourceName ?? string.Empty));
                return StageCatalog.Default;
            }

            try
            {
                return Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return StageCatalog.Default;
            }
        }

        private static ItemSpec ReadItem(ServerDataJson.Fields entry)
        {
            return new ItemSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                entry.ReadInt(HealItem, 0),
                entry.ReadInt(ScoreItem, 0),
                entry.ReadString(NameKeyItem, null));
        }

        private static StageSpec ReadStage(ServerDataJson.Fields entry)
        {
            var sections = SpecJsonReader.ReadList(entry, SectionsItem, SectionItemNames, ReadSection);
            if (sections == null)
            {
                entry.Require(SectionsItem);
            }

            return new StageSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                sections,
                entry.ReadFloat(LeftItem, StageSpec.DefaultLeft),
                entry.ReadFloat(PlayerXItem, StageSpec.DefaultPlayerX),
                entry.ReadFloat(PlayerZItem, StageSpec.DefaultPlayerZ),
                entry.ReadString(NameKeyItem, null));
        }

        private static SectionSpec ReadSection(ServerDataJson.Fields entry)
        {
            var waves = SpecJsonReader.ReadList(entry, WavesItem, WaveItemNames, ReadWave);
            return new SectionSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                entry.ToFloat(entry.ItemPath(RightItem), entry.Require(RightItem)),
                waves ?? new List<WaveSpec>(),
                SpecJsonReader.ReadList(entry, PropsItem, PropItemNames, ReadProp));
        }

        private static WaveSpec ReadWave(ServerDataJson.Fields entry)
        {
            entry.Require(EnemiesItem);
            return new WaveSpec(SpecJsonReader.ReadList(entry, EnemiesItem, SpawnItemNames, ReadSpawn));
        }

        private static SpawnSpec ReadSpawn(ServerDataJson.Fields entry)
        {
            return new SpawnSpec(
                SpecJsonReader.RequireText(entry, EnemyItem),
                entry.ToFloat(entry.ItemPath(XItem), entry.Require(XItem)),
                entry.ReadFloat(ZItem, 0f),
                entry.ReadBool(BossItem, false));
        }

        private static PropSpec ReadProp(ServerDataJson.Fields entry)
        {
            return new PropSpec(
                entry.ToFloat(entry.ItemPath(XItem), entry.Require(XItem)),
                entry.ReadFloat(ZItem, 0f),
                entry.ReadInt(HealthItem, PropSpec.DefaultHealth),
                entry.ReadString(DropItem, null));
        }
    }
}

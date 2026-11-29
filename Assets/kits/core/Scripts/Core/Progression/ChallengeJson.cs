using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 項目の名前を ChallengeSpec・ChallengeDefinition・ChallengeSeason のコンストラクターの引数名にそろえるのは、値の検査を型に任せたまま、
    // 引っかかった項目 (challenges[2].target など) を例外の引数名から示せるようにするため。
    public static class ChallengeJson
    {
        public const string ResourcePath = "Tuning/challenges";

        public const string ChallengesItem = "challenges";
        public const string DailyCountItem = "dailyCount";
        public const string WeeklyCountItem = "weeklyCount";
        public const string SeedItem = "seed";
        public const string WeekStartItem = "weekStart";
        public const string SeasonsItem = "seasons";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string DescriptionKeyItem = "descriptionKey";
        public const string CadenceItem = "cadence";
        public const string StatItem = "stat";
        public const string TargetItem = "target";
        public const string RewardXpItem = "rewardXp";
        public const string SeasonIdItem = "seasonId";

        public const string StartItem = "start";
        public const string EndItem = "end";

        private const string _kind = "challenge JSON";

        // 日付だけなら UTC のその日の 0 時と読む。時間帯を書かせないのは、端末の時間帯で読み替えて端末ごとに期間がずれないようにするため。
        private static readonly string[] _timeFormats = { "yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm:ss'Z'" };

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            ChallengesItem,
            DailyCountItem,
            WeeklyCountItem,
            SeedItem,
            WeekStartItem,
            SeasonsItem,
        };

        public static IReadOnlyList<string> ChallengeItemNames { get; } = new[]
        {
            IdItem,
            NameKeyItem,
            DescriptionKeyItem,
            CadenceItem,
            StatItem,
            TargetItem,
            RewardXpItem,
            SeasonIdItem,
        };

        public static IReadOnlyList<string> SeasonItemNames { get; } = new[] { IdItem, NameKeyItem, StartItem, EndItem };

        public static ChallengeSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var challenges = SpecJsonReader.ReadList(fields, ChallengesItem, ChallengeItemNames, ReadChallenge);
                var dailyCount = fields.ReadInt(DailyCountItem, ChallengeSpec.DefaultDailyCount);
                var weeklyCount = fields.ReadInt(WeeklyCountItem, ChallengeSpec.DefaultWeeklyCount);
                var seed = fields.ReadInt(SeedItem, ChallengeSpec.DefaultSeed);
                var weekStart = fields.ReadEnum(WeekStartItem, ChallengeSpec.DefaultWeekStart);
                var seasons = SpecJsonReader.ReadList(fields, SeasonsItem, SeasonItemNames, ReadSeason);
                return SpecJsonReader.Build(
                    fields, ItemNames, () => new ChallengeSpec(challenges, dailyCount, weeklyCount, seed, weekStart, seasons));
            });
        }

        private static ChallengeDefinition ReadChallenge(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var descriptionKey = entry.ReadString(DescriptionKeyItem, null);
            var cadence = entry.ToEnum<ChallengeCadence>(entry.ItemPath(CadenceItem), entry.Require(CadenceItem));
            var stat = entry.ToEnum<PlayerStat>(entry.ItemPath(StatItem), entry.Require(StatItem));
            var target = entry.ToInt(entry.ItemPath(TargetItem), entry.Require(TargetItem));
            var rewardXp = entry.ReadInt(RewardXpItem, ChallengeDefinition.DefaultRewardXp);
            var seasonId = entry.ReadString(SeasonIdItem, null);
            return new ChallengeDefinition(id, nameKey, descriptionKey, cadence, stat, target, rewardXp, seasonId);
        }

        private static ChallengeSeason ReadSeason(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var start = ReadTime(entry, StartItem);
            var end = ReadTime(entry, EndItem);
            return new ChallengeSeason(id, nameKey, start, end);
        }

        private static DateTime ReadTime(ServerDataJson.Fields entry, string name)
        {
            var text = SpecJsonReader.RequireText(entry, name);
            if (!DateTime.TryParseExact(
                text.Trim(), _timeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time))
            {
                throw entry.Rejected(entry.ItemPath(name), $"'{text}' must be a UTC date (2026-12-01) or time (2026-12-01T17:00:00Z)");
            }

            return time;
        }
    }
}

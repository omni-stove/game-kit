using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class ChallengeSpec
    {
        public const int DefaultDailyCount = 3;
        public const int DefaultWeeklyCount = 2;
        public const int DefaultSeed = 0;
        public const DayOfWeek DefaultWeekStart = DayOfWeek.Monday;

        public static IReadOnlyList<ChallengeDefinition> DefaultChallenges { get; } = Array.AsReadOnly(new[]
        {
            new ChallengeDefinition("daily-kills", "challenge.daily-kills", "challenge.daily-kills.description", ChallengeCadence.Daily, PlayerStat.Kills, 10, 500),
            new ChallengeDefinition("daily-headshots", "challenge.daily-headshots", "challenge.daily-headshots.description", ChallengeCadence.Daily, PlayerStat.Headshots, 3, 500),
            new ChallengeDefinition("daily-assists", "challenge.daily-assists", "challenge.daily-assists.description", ChallengeCadence.Daily, PlayerStat.Assists, 5, 500),
            new ChallengeDefinition("daily-matches", "challenge.daily-matches", "challenge.daily-matches.description", ChallengeCadence.Daily, PlayerStat.MatchesPlayed, 3, 750),
            new ChallengeDefinition("daily-win", "challenge.daily-win", "challenge.daily-win.description", ChallengeCadence.Daily, PlayerStat.MatchesWon, 1, 750),
            new ChallengeDefinition("weekly-kills", "challenge.weekly-kills", "challenge.weekly-kills.description", ChallengeCadence.Weekly, PlayerStat.Kills, 100, 3000),
            new ChallengeDefinition("weekly-melee", "challenge.weekly-melee", "challenge.weekly-melee.description", ChallengeCadence.Weekly, PlayerStat.MeleeKills, 10, 3000),
            new ChallengeDefinition("weekly-wins", "challenge.weekly-wins", "challenge.weekly-wins.description", ChallengeCadence.Weekly, PlayerStat.MatchesWon, 10, 4000),
        });

        // シーズンの日付はゲームごとの運営の予定なので、既定では持たない。
        public static IReadOnlyList<ChallengeSeason> DefaultSeasons { get; } = Array.AsReadOnly(Array.Empty<ChallengeSeason>());

        public static ChallengeSpec Default { get; } = new ChallengeSpec();

        public ChallengeSpec(
            IReadOnlyList<ChallengeDefinition> challenges = null,
            int dailyCount = DefaultDailyCount,
            int weeklyCount = DefaultWeeklyCount,
            int seed = DefaultSeed,
            DayOfWeek weekStart = DefaultWeekStart,
            IReadOnlyList<ChallengeSeason> seasons = null)
        {
            DailyCount = SpecGuard.NonNegative(dailyCount, nameof(dailyCount));
            WeeklyCount = SpecGuard.NonNegative(weeklyCount, nameof(weeklyCount));
            Seed = seed;
            WeekStart = SpecGuard.Defined(weekStart, nameof(weekStart));
            Seasons = seasons == null ? DefaultSeasons : SortedSeasons(seasons, nameof(seasons));
            Challenges = challenges == null
                ? DefaultChallenges
                : Array.AsReadOnly(SpecLists.UniqueById(challenges, c => c.Id, nameof(challenges)));
            foreach (var challenge in Challenges)
            {
                if (challenge.SeasonId.Length > 0 && FindSeason(challenge.SeasonId) == null)
                {
                    throw new ArgumentException(
                        $"challenge '{challenge.Id}' names the season '{challenge.SeasonId}', which is not in seasons", nameof(challenges));
                }
            }
        }

        public IReadOnlyList<ChallengeDefinition> Challenges { get; }

        public int DailyCount { get; }

        public int WeeklyCount { get; }

        public int Seed { get; }

        public DayOfWeek WeekStart { get; }

        // 始まりの早い順。
        public IReadOnlyList<ChallengeSeason> Seasons { get; }

        public ChallengeDefinition Find(string id)
        {
            return SpecLists.FindById(Challenges, c => c.Id, id);
        }

        public ChallengeSeason FindSeason(string id)
        {
            return SpecLists.FindById(Seasons, s => s.Id, id);
        }

        public int CountOf(ChallengeCadence cadence)
        {
            switch (cadence)
            {
                case ChallengeCadence.Daily:
                    return DailyCount;
                case ChallengeCadence.Weekly:
                    return WeeklyCount;
                case ChallengeCadence.Season:
                    // シーズンの課題は期間中ずっと並べる前提で作るので、候補から選ばずに全部出す。
                    return int.MaxValue;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cadence), cadence, "cadence must be a ChallengeCadence value");
            }
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "challenges={0} daily={1} weekly={2} seed={3} weekStart={4} seasons={5}",
                Challenges.Count, DailyCount, WeeklyCount, Seed, WeekStart, Seasons.Count);
        }

        // 重なりを断るのは、ある時刻のシーズンが 1 つに決まらないと、端末ごとに違うシーズンの課題を出しうるため。
        private static ReadOnlyCollection<ChallengeSeason> SortedSeasons(IReadOnlyList<ChallengeSeason> seasons, string name)
        {
            var sorted = new List<ChallengeSeason>(SpecLists.UniqueById(seasons, s => s.Id, name));
            sorted.Sort((a, b) => a.StartUtc.CompareTo(b.StartUtc));
            for (var i = 1; i < sorted.Count; i++)
            {
                if (sorted[i].StartUtc < sorted[i - 1].EndUtc)
                {
                    throw new ArgumentException($"season '{sorted[i].Id}' starts before season '{sorted[i - 1].Id}' ends", name);
                }
            }

            return sorted.AsReadOnly();
        }
    }

    public sealed class ChallengeDefinition
    {
        public const int DefaultRewardXp = 0;

        public ChallengeDefinition(
            string id,
            string nameKey,
            string descriptionKey,
            ChallengeCadence cadence,
            PlayerStat stat,
            int target,
            int rewardXp = DefaultRewardXp,
            string seasonId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            DisplayNameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            Cadence = SpecGuard.Defined(cadence, nameof(cadence));
            Stat = SpecGuard.Defined(stat, nameof(stat));
            Target = SpecGuard.AtLeast(target, 1, nameof(target));
            RewardXp = SpecGuard.NonNegative(rewardXp, nameof(rewardXp));
            SeasonId = SpecGuard.ReferenceId(seasonId);
            if (SeasonId.Length > 0 && Cadence != ChallengeCadence.Season)
            {
                throw new ArgumentException("seasonId is only for Season challenges, not " + Cadence, nameof(seasonId));
            }
        }

        public string Id { get; }

        public string DisplayNameKey { get; }

        public string DescriptionKey { get; }

        public ChallengeCadence Cadence { get; }

        public PlayerStat Stat { get; }

        public int Target { get; }

        public int RewardXp { get; }

        // 空ならどのシーズンにも出す。
        public string SeasonId { get; }

        public bool BelongsTo(ChallengeSeason season)
        {
            return Cadence == ChallengeCadence.Season
                && season != null
                && (SeasonId.Length == 0 || string.Equals(SeasonId, season.Id, StringComparison.Ordinal));
        }
    }

    public sealed class ChallengeSeason
    {
        public ChallengeSeason(string id, string nameKey, DateTime start, DateTime end)
        {
            Id = SpecLists.Id(id, nameof(id));
            DisplayNameKey = SpecGuard.NameKey(nameKey);
            StartUtc = ChallengeSchedule.ToUtc(start, nameof(start));
            EndUtc = ChallengeSchedule.ToUtc(end, nameof(end));
            if (EndUtc <= StartUtc)
            {
                throw new ArgumentException(
                    $"end ({ChallengeSchedule.Format(EndUtc)}) must be after start ({ChallengeSchedule.Format(StartUtc)})", nameof(end));
            }
        }

        public string Id { get; }

        public string DisplayNameKey { get; }

        public DateTime StartUtc { get; }

        // この時刻はもう次の期間に入る。
        public DateTime EndUtc { get; }

        public bool Contains(DateTime utc)
        {
            var at = ChallengeSchedule.ToUtc(utc, nameof(utc));
            return at >= StartUtc && at < EndUtc;
        }
    }
}

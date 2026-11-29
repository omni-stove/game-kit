using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChallengeScheduleTests
    {
        // 2026-11-29 は日曜日。
        private static readonly DateTime _sunday = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

        private static readonly ChallengeDefinition[] _dailyPool =
        {
            Daily("a"),
            Daily("b"),
            Daily("c"),
            Daily("d"),
            Daily("e"),
        };

        private static readonly string[] _poolIds = { "a", "b", "c", "d", "e" };
        private static readonly string[] _dailyWeeklySeasonIds = { "d", "w", "s" };
        private static readonly string[] _seasonIds = { "autumn", "winter" };
        private static readonly string[] _autumnIds = { "every", "autumn-only" };
        private static readonly string[] _winterIds = { "every", "winter-only" };
        private static readonly string[] _defaultIds = { "daily-kills", "daily-assists", "daily-matches", "daily-win", "weekly-kills", "weekly-wins" };

        private static readonly ChallengeSeason _autumn = new ChallengeSeason(
            "autumn", "season.autumn", Utc(2026, 9, 1), Utc(2026, 12, 1));

        private static readonly ChallengeSeason _winter = new ChallengeSeason(
            "winter", "season.winter", Utc(2026, 12, 1), Utc(2027, 3, 1));

        [Test]
        public void TheDailyPeriodIsTheUtcDay()
        {
            var period = ChallengeSchedule.DailyPeriod(new DateTime(2026, 11, 29, 23, 59, 59, DateTimeKind.Utc));

            Assert.That(period.Cadence, Is.EqualTo(ChallengeCadence.Daily));
            Assert.That(period.Key, Is.EqualTo("daily:2026-11-29"));
            Assert.That(period.StartUtc, Is.EqualTo(Utc(2026, 11, 29)));
            Assert.That(period.EndUtc, Is.EqualTo(Utc(2026, 11, 30)));
            Assert.That(period.StartUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(period.Remaining(new DateTime(2026, 11, 29, 23, 0, 0, DateTimeKind.Utc)), Is.EqualTo(TimeSpan.FromHours(1)));
            Assert.That(period.Remaining(Utc(2026, 12, 2)), Is.EqualTo(TimeSpan.Zero));
            Assert.That(period.ToString(), Is.EqualTo("daily:2026-11-29 2026-11-29T00:00:00Z..2026-11-30T00:00:00Z"));
        }

        [Test]
        public void TheDayTurnsAtUtcMidnight()
        {
            var lastSecond = new DateTime(2026, 11, 29, 23, 59, 59, DateTimeKind.Utc);

            Assert.That(ChallengeSchedule.DailyPeriod(Utc(2026, 11, 29)).Key, Is.EqualTo("daily:2026-11-29"));
            Assert.That(ChallengeSchedule.DailyPeriod(lastSecond).Key, Is.EqualTo("daily:2026-11-29"));
            Assert.That(ChallengeSchedule.DailyPeriod(lastSecond.AddSeconds(1)).Key, Is.EqualTo("daily:2026-11-30"));
        }

        [Test]
        public void ALocalTimeIsReadAsTheSameUtcInstant()
        {
            var local = _sunday.ToLocalTime();

            Assert.That(ChallengeSchedule.DailyPeriod(local), Is.EqualTo(ChallengeSchedule.DailyPeriod(_sunday)));
        }

        [Test]
        public void ATimeWithoutAZoneIsRejected()
        {
            var unspecified = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Unspecified);
            var schedule = new ChallengeSchedule(ChallengeSpec.Default);

            Assert.That(Assert.Throws<ArgumentException>(() => ChallengeSchedule.DailyPeriod(unspecified)).ParamName, Is.EqualTo("utcNow"));
            Assert.Throws<ArgumentException>(() => schedule.Active(unspecified));
        }

        [Test]
        public void TheWeekStartsOnTheConfiguredDay()
        {
            var monday = new ChallengeSchedule(new ChallengeSpec(weekStart: DayOfWeek.Monday));
            var sunday = new ChallengeSchedule(new ChallengeSpec(weekStart: DayOfWeek.Sunday));

            var mondayWeek = monday.WeeklyPeriod(_sunday);
            Assert.That(mondayWeek.Key, Is.EqualTo("weekly:2026-11-23"));
            Assert.That(mondayWeek.StartUtc, Is.EqualTo(Utc(2026, 11, 23)));
            Assert.That(mondayWeek.EndUtc, Is.EqualTo(Utc(2026, 11, 30)));
            Assert.That(monday.WeeklyPeriod(Utc(2026, 11, 30)).Key, Is.EqualTo("weekly:2026-11-30"));
            Assert.That(monday.WeeklyPeriod(Utc(2026, 11, 23)).Key, Is.EqualTo("weekly:2026-11-23"));

            Assert.That(sunday.WeeklyPeriod(_sunday).Key, Is.EqualTo("weekly:2026-11-29"));
            Assert.That(sunday.WeeklyPeriod(new DateTime(2026, 11, 28, 23, 59, 59, DateTimeKind.Utc)).Key, Is.EqualTo("weekly:2026-11-22"));
        }

        [Test]
        public void TheSameDayPicksTheSameChallengesOnEveryDevice()
        {
            var spec = new ChallengeSpec(_dailyPool, dailyCount: 2, weeklyCount: 0, seed: 7);
            var first = new ChallengeSchedule(spec);
            var second = new ChallengeSchedule(new ChallengeSpec(_dailyPool, dailyCount: 2, weeklyCount: 0, seed: 7));

            var morning = Ids(first.Active(Utc(2026, 11, 29)));
            var night = Ids(first.Active(new DateTime(2026, 11, 29, 23, 59, 59, DateTimeKind.Utc)));
            var otherDevice = Ids(second.Active(_sunday.ToLocalTime()));

            Assert.That(morning.Length, Is.EqualTo(2));
            Assert.That(morning.Distinct().Count(), Is.EqualTo(2), "a day never picks the same challenge twice");
            Assert.That(morning, Is.SubsetOf(_dailyPool.Select(c => c.Id)));
            Assert.That(night, Is.EqualTo(morning));
            Assert.That(otherDevice, Is.EqualTo(morning));
        }

        [Test]
        public void TheDailyPicksRotateFromDayToDay()
        {
            var schedule = new ChallengeSchedule(new ChallengeSpec(_dailyPool, dailyCount: 1, weeklyCount: 0));
            var seen = new HashSet<string>();
            for (var day = 0; day < 28; day++)
            {
                var active = schedule.Active(Utc(2026, 11, 1).AddDays(day));
                Assert.That(active.Count, Is.EqualTo(1));
                Assert.That(active[0].Period.Key, Is.EqualTo(ChallengeSchedule.DailyPeriod(Utc(2026, 11, 1).AddDays(day)).Key));
                seen.Add(active[0].Definition.Id);
            }

            Assert.That(seen.Count, Is.GreaterThan(1), "28 days of one pick from five should not all be the same");
        }

        [Test]
        public void TheSeedChangesThePicks()
        {
            var zero = new ChallengeSchedule(new ChallengeSpec(_dailyPool, dailyCount: 1, weeklyCount: 0, seed: 0));
            var other = new ChallengeSchedule(new ChallengeSpec(_dailyPool, dailyCount: 1, weeklyCount: 0, seed: 12345));
            var zeroDays = new List<string>();
            var otherDays = new List<string>();
            for (var day = 0; day < 28; day++)
            {
                zeroDays.Add(zero.Active(Utc(2026, 11, 1).AddDays(day))[0].Definition.Id);
                otherDays.Add(other.Active(Utc(2026, 11, 1).AddDays(day))[0].Definition.Id);
            }

            Assert.That(otherDays, Is.Not.EqualTo(zeroDays));
        }

        [Test]
        public void ACountAboveThePoolPicksTheWholePoolAndZeroPicksNone()
        {
            var all = new ChallengeSchedule(new ChallengeSpec(_dailyPool, dailyCount: 9, weeklyCount: 0));
            var none = new ChallengeSchedule(new ChallengeSpec(_dailyPool, dailyCount: 0, weeklyCount: 0));

            Assert.That(Ids(all.Active(_sunday)), Is.EquivalentTo(_poolIds));
            Assert.That(none.Active(_sunday), Is.Empty);
        }

        [Test]
        public void TheActiveListIsDailyThenWeeklyThenSeason()
        {
            var challenges = new[]
            {
                Season("s"),
                Weekly("w"),
                Daily("d"),
            };
            var schedule = new ChallengeSchedule(new ChallengeSpec(challenges, 1, 1, 0, DayOfWeek.Monday, new[] { _autumn }));

            var active = schedule.Active(_sunday);

            Assert.That(Ids(active), Is.EqualTo(_dailyWeeklySeasonIds));
            Assert.That(active[0].Period.Key, Is.EqualTo("daily:2026-11-29"));
            Assert.That(active[1].Period.Key, Is.EqualTo("weekly:2026-11-23"));
            Assert.That(active[2].Period.Key, Is.EqualTo("season:autumn"));
            Assert.That(active[2].Period.StartUtc, Is.EqualTo(Utc(2026, 9, 1)));
            Assert.That(active[2].Period.EndUtc, Is.EqualTo(Utc(2026, 12, 1)));
        }

        [Test]
        public void TheSeasonSwitchesAtItsEnd()
        {
            var schedule = new ChallengeSchedule(new ChallengeSpec(Array.Empty<ChallengeDefinition>(), seasons: new[] { _winter, _autumn }));
            var lastSecond = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

            Assert.That(schedule.Spec.Seasons.Select(s => s.Id), Is.EqualTo(_seasonIds), "seasons sort by start");
            Assert.That(schedule.SeasonAt(Utc(2026, 8, 31)), Is.Null);
            Assert.That(schedule.NextSeason(Utc(2026, 8, 31)), Is.SameAs(_autumn));
            Assert.That(schedule.SeasonAt(Utc(2026, 9, 1)), Is.SameAs(_autumn));
            Assert.That(schedule.SeasonAt(lastSecond), Is.SameAs(_autumn));
            Assert.That(schedule.NextSeason(lastSecond), Is.SameAs(_winter));
            Assert.That(schedule.SeasonAt(Utc(2026, 12, 1)), Is.SameAs(_winter));
            Assert.That(schedule.SeasonAt(Utc(2027, 3, 1)), Is.Null, "the end is already outside the season");
            Assert.That(schedule.NextSeason(Utc(2027, 3, 1)), Is.Null);
            Assert.That(schedule.TryPeriodOf(ChallengeCadence.Season, Utc(2027, 3, 1), out _), Is.False);
            Assert.That(schedule.TryPeriodOf(ChallengeCadence.Season, Utc(2026, 12, 1), out var period), Is.True);
            Assert.That(period.Key, Is.EqualTo("season:winter"));
        }

        [Test]
        public void SeasonChallengesShowOnlyInTheirSeason()
        {
            var challenges = new[]
            {
                Season("every"),
                Season("autumn-only", "autumn"),
                Season("winter-only", "winter"),
            };
            var schedule = new ChallengeSchedule(new ChallengeSpec(challenges, 0, 0, 0, DayOfWeek.Monday, new[] { _autumn, _winter }));

            Assert.That(Ids(schedule.Active(_sunday)), Is.EqualTo(_autumnIds));
            Assert.That(Ids(schedule.Active(Utc(2026, 12, 1))), Is.EqualTo(_winterIds));
            Assert.That(schedule.Active(Utc(2027, 3, 1)), Is.Empty, "no season, no season challenges");
        }

        [Test]
        public void TheSpecRejectsBadSeasons()
        {
            var overlapping = new ChallengeSeason("late-autumn", null, Utc(2026, 11, 1), Utc(2026, 12, 15));

            Assert.That(
                Assert.Throws<ArgumentException>(() => new ChallengeSpec(seasons: new[] { _autumn, overlapping })).ParamName,
                Is.EqualTo("seasons"));
            Assert.That(
                Assert.Throws<ArgumentException>(() => new ChallengeSeason("x", null, Utc(2026, 1, 2), Utc(2026, 1, 2))).ParamName,
                Is.EqualTo("end"));
            Assert.That(
                Assert.Throws<ArgumentException>(() => new ChallengeSpec(new[] { Season("s", "spring") }, seasons: new[] { _autumn })).ParamName,
                Is.EqualTo("challenges"));
            Assert.That(
                Assert.Throws<ArgumentException>(
                    () => new ChallengeDefinition("d", null, null, ChallengeCadence.Daily, PlayerStat.Kills, 1, 0, "autumn")).ParamName,
                Is.EqualTo("seasonId"));
        }

        [Test]
        public void TheDefaultSpecPicksThreeDailyAndTwoWeekly()
        {
            var active = new ChallengeSchedule(ChallengeSpec.Default).Active(_sunday);

            Assert.That(active.Count(a => a.Definition.Cadence == ChallengeCadence.Daily), Is.EqualTo(3));
            Assert.That(active.Count(a => a.Definition.Cadence == ChallengeCadence.Weekly), Is.EqualTo(2));
            Assert.That(active.Count(a => a.Definition.Cadence == ChallengeCadence.Season), Is.EqualTo(0));
        }

        [Test]
        public void TheDefaultChallengesOnlyUseStatsEveryGenreHas()
        {
            Assert.That(ChallengeSpec.DefaultChallenges.Select(c => c.Id), Is.EqualTo(_defaultIds));
            foreach (var challenge in ChallengeSpec.DefaultChallenges)
            {
                Assert.That(PlayerStat.IsBuiltIn(challenge.Stat), Is.True, challenge.Id);
            }
        }

        [Test]
        public void AChallengeTakesAStatTheGameCountsByIdButNotABlankOne()
        {
            Assert.That(Daily("laps", " laps ").Stat, Is.EqualTo("laps"));
            Assert.That(Assert.Throws<ArgumentException>(() => Daily("blank", " ")).ParamName, Is.EqualTo("stat"));
            Assert.That(Assert.Throws<ArgumentException>(() => Daily("none", null)).ParamName, Is.EqualTo("stat"));
        }

        internal static ChallengeDefinition Daily(string id, string stat = PlayerStat.Kills, int target = 1, int rewardXp = 0)
        {
            return new ChallengeDefinition(id, null, null, ChallengeCadence.Daily, stat, target, rewardXp);
        }

        internal static ChallengeDefinition Weekly(string id, string stat = PlayerStat.Kills, int target = 1, int rewardXp = 0)
        {
            return new ChallengeDefinition(id, null, null, ChallengeCadence.Weekly, stat, target, rewardXp);
        }

        internal static ChallengeDefinition Season(string id, string seasonId = null, string stat = PlayerStat.Kills, int target = 1, int rewardXp = 0)
        {
            return new ChallengeDefinition(id, null, null, ChallengeCadence.Season, stat, target, rewardXp, seasonId);
        }

        internal static DateTime Utc(int year, int month, int day)
        {
            return new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);
        }

        private static string[] Ids(IReadOnlyList<ChallengeAssignment> active)
        {
            return active.Select(a => a.Definition.Id).ToArray();
        }
    }
}

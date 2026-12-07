using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChallengeTrackerTests
    {
        private static readonly ProgressionSpec _progression = new ProgressionSpec(
            100, 30, 250, 500, new[] { 0, 100, 300, 600 }, Array.Empty<ProgressionUnlock>());

        private static readonly ChallengeSeason _autumn = new ChallengeSeason(
            "autumn", null, ChallengeScheduleTests.Utc(2026, 9, 1), ChallengeScheduleTests.Utc(2026, 12, 1));

        private static readonly ChallengeSeason _winter = new ChallengeSeason(
            "winter", null, ChallengeScheduleTests.Utc(2026, 12, 1), ChallengeScheduleTests.Utc(2027, 3, 1));

        // 候補を周期ごとに 1 つにして、どの日に何が出るかを種によらず決める。
        private static readonly ChallengeSpec _spec = new ChallengeSpec(
            new[]
            {
                ChallengeScheduleTests.Daily("daily-kills", PlayerStat.Kills, 3, 120),
                ChallengeScheduleTests.Weekly("weekly-wins", PlayerStat.MatchesWon, 2, 400),
                ChallengeScheduleTests.Season("autumn-matches", "autumn", PlayerStat.MatchesPlayed, 5, 50),
                ChallengeScheduleTests.Season("winter-assists", "winter", PlayerStat.Assists, 1, 70),
            },
            1,
            1,
            0,
            DayOfWeek.Monday,
            new[] { _autumn, _winter });

        private static readonly int[] _zeroes = { 0, 0, 0 };

        private static readonly string[] _progressTexts =
        {
            "daily-kills 2/3 daily:2026-11-29",
            "weekly-wins 1/2 weekly:2026-11-23",
            "autumn-matches 1/5 season:autumn",
        };

        private static readonly string[] _dailyKillsOnly = { "daily-kills" };
        private static readonly string[] _allThreeCompleted = { "daily-kills", "weekly-wins", "autumn-matches" };
        private static readonly string[] _winterIds = { "daily-kills", "weekly-wins", "winter-assists" };
        private static readonly string[] _dailyAndWeeklyIds = { "daily-kills", "weekly-wins" };
        private static readonly string[] _firstKillOfTheDay = { "daily-kills 1/10 daily:2026-11-29" };

        // 2026-11-29 は日曜日で、autumn の最後の週。
        private static readonly DateTime _sunday = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

        private readonly ChallengeTracker _tracker = new ChallengeTracker(_spec, new ProgressionLedger(_progression));

        [Test]
        public void RefreshStartsEachChallengeFromTheProfilesCurrentCount()
        {
            var profile = new PlayerProfile(0, 40, 3, 9, 4, 6);

            var state = _tracker.Refresh(ChallengeState.Empty, profile, _sunday);

            Assert.That(state.Entries, Is.EqualTo(new[]
            {
                new ChallengeEntry("daily-kills", "daily:2026-11-29", 40, false),
                new ChallengeEntry("weekly-wins", "weekly:2026-11-23", 4, false),
                new ChallengeEntry("autumn-matches", "season:autumn", 9, false),
            }));
            Assert.That(_tracker.Refresh(state, new PlayerProfile(0, 45, 3, 10, 5, 6), _sunday.AddHours(1)), Is.SameAs(state), "the same periods keep the state");
        }

        [Test]
        public void ProgressIsTheCountSinceThePeriodStarted()
        {
            var state = _tracker.Refresh(ChallengeState.Empty, new PlayerProfile(0, 40, 3, 9, 4, 6), _sunday);

            var progress = _tracker.Progress(state, new PlayerProfile(0, 42, 3, 10, 5, 6), _sunday.AddHours(2));

            Assert.That(progress.Select(p => p.ToString()), Is.EqualTo(_progressTexts));
            Assert.That(progress[0].Fraction, Is.EqualTo(2f / 3f).Within(1e-6f));
            Assert.That(progress[0].RewardXp, Is.EqualTo(120));
            Assert.That(progress[0].Period.EndUtc, Is.EqualTo(ChallengeScheduleTests.Utc(2026, 11, 30)));
            Assert.That(progress[1].Period.Remaining(_sunday), Is.EqualTo(TimeSpan.FromHours(12)));
        }

        [Test]
        public void ReachingTheTargetCompletesOnceAndPaysTheRewardThroughTheLedger()
        {
            var start = new PlayerProfile(50, 40, 3, 9, 4, 6);
            var state = _tracker.Refresh(ChallengeState.Empty, start, _sunday);
            var played = new PlayerProfile(80, 43, 3, 10, 5, 6);

            var update = _tracker.Record(state, start, played, _sunday.AddHours(1));

            Assert.That(update.Completed.Select(c => c.Id), Is.EqualTo(_dailyKillsOnly));
            Assert.That(update.Award.Xp, Is.EqualTo(120));
            Assert.That(update.Profile, Is.EqualTo(new PlayerProfile(200, 43, 3, 10, 5, 6)), "only the xp changes");
            Assert.That(update.Award.PreviousLevel, Is.EqualTo(1));
            Assert.That(update.Award.Level, Is.EqualTo(2));
            Assert.That(update.Award.LeveledUp, Is.True);
            Assert.That(update.State.Find("daily-kills", "daily:2026-11-29").Completed, Is.True);
            Assert.That(update.State.Find("weekly-wins", "weekly:2026-11-23").Completed, Is.False);

            var again = _tracker.Record(update.State, update.Profile, new PlayerProfile(200, 50, 3, 10, 5, 6), _sunday.AddHours(2));
            Assert.That(again.Completed, Is.Empty, "a completed challenge does not pay twice");
            Assert.That(again.Award.Xp, Is.EqualTo(0));
            Assert.That(again.Profile.Xp, Is.EqualTo(200));
            Assert.That(again.State, Is.SameAs(update.State));
            Assert.That(_tracker.Progress(again.State, again.Profile, _sunday.AddHours(2))[0].Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void ChallengesCompletedTogetherAddUpInTheirOrder()
        {
            var start = new PlayerProfile(0, 0, 0, 0, 0);
            var state = _tracker.Refresh(ChallengeState.Empty, start, _sunday);

            var update = _tracker.Record(state, start, new PlayerProfile(0, 3, 0, 5, 2), _sunday);

            Assert.That(update.Completed.Select(c => c.Id), Is.EqualTo(_allThreeCompleted));
            Assert.That(update.Award.Xp, Is.EqualTo(570));
            Assert.That(update.Profile.Xp, Is.EqualTo(570));
            Assert.That(update.Award.Level, Is.EqualTo(3));
        }

        [Test]
        public void TheNextDayReplacesTheDailyAndTheNextWeekReplacesTheWeekly()
        {
            var start = new PlayerProfile(0, 40, 3, 9, 4, 6);
            var state = _tracker.Refresh(ChallengeState.Empty, start, _sunday.AddHours(-12));
            var completed = _tracker.Record(state, start, new PlayerProfile(0, 43, 3, 9, 5, 6), _sunday).State;

            var monday = _tracker.Refresh(completed, new PlayerProfile(120, 43, 3, 9, 5, 6), ChallengeScheduleTests.Utc(2026, 11, 30));

            Assert.That(monday.Entries, Is.EqualTo(new[]
            {
                new ChallengeEntry("daily-kills", "daily:2026-11-30", 43, false),
                new ChallengeEntry("weekly-wins", "weekly:2026-11-30", 5, false),
                new ChallengeEntry("autumn-matches", "season:autumn", 9, false),
            }));
            Assert.That(monday.Entries[2], Is.SameAs(completed.Entries[2]), "autumn runs until 2026-12-01");

            var saturday = new DateTime(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
            var friday = _tracker.Refresh(ChallengeState.Empty, new PlayerProfile(0, 40, 3, 9, 4, 6), saturday.AddDays(-1));
            var nextDay = _tracker.Refresh(friday, new PlayerProfile(0, 41, 3, 9, 5, 6), saturday);
            Assert.That(nextDay.Entries[0], Is.EqualTo(new ChallengeEntry("daily-kills", "daily:2026-11-28", 41, false)));
            Assert.That(nextDay.Entries[1], Is.SameAs(friday.Entries[1]), "the week has not turned, so the weekly keeps its start");
        }

        [Test]
        public void TheFirstKillAfterTheDayTurnsCountsForTheNewDay()
        {
            var tracker = new ChallengeTracker(
                new ChallengeSpec(
                    new[] { ChallengeScheduleTests.Daily("daily-kills", PlayerStat.Kills, 10, 120) },
                    1,
                    0,
                    0,
                    DayOfWeek.Monday,
                    Array.Empty<ChallengeSeason>()),
                new ProgressionLedger(_progression));
            var yesterday = new PlayerProfile(0, 40, 3, 9, 4, 6);
            var saturday = tracker.Refresh(ChallengeState.Empty, yesterday, _sunday.AddDays(-1));
            var justAfterMidnight = ChallengeScheduleTests.Utc(2026, 11, 29).AddSeconds(1);

            var update = tracker.Record(saturday, yesterday, new PlayerProfile(0, 41, 3, 9, 4, 6), justAfterMidnight);

            Assert.That(update.State.Find("daily-kills", "daily:2026-11-29").Baseline, Is.EqualTo(40));
            Assert.That(
                tracker.Progress(update.State, update.Profile, justAfterMidnight).Select(p => p.ToString()),
                Is.EqualTo(_firstKillOfTheDay));
        }

        [Test]
        public void TheSeasonChallengesSwitchWithTheSeason()
        {
            var autumnState = _tracker.Refresh(ChallengeState.Empty, new PlayerProfile(0, 0, 0, 2, 0, 1), _sunday);
            var lastSecond = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

            Assert.That(autumnState.Entries.Select(e => e.Id), Does.Contain("autumn-matches"));
            var stillAutumn = _tracker.Progress(autumnState, new PlayerProfile(0, 0, 0, 4, 0, 1), _sunday.AddHours(1));
            Assert.That(stillAutumn.Single(p => p.Id == "autumn-matches").Current, Is.EqualTo(2));

            var openedWinter = new PlayerProfile(0, 0, 0, 9, 0, 3);
            var winterUpdate = _tracker.Record(autumnState, openedWinter, openedWinter, lastSecond.AddSeconds(1));

            Assert.That(winterUpdate.State.Entries.Select(e => e.Id), Is.EqualTo(_winterIds));
            Assert.That(winterUpdate.State.Find("autumn-matches", "season:autumn"), Is.Null, "the old season is dropped");
            Assert.That(winterUpdate.Completed, Is.Empty, "matches after autumn ended do not count for autumn");
            Assert.That(winterUpdate.State.Find("winter-assists", "season:winter").Baseline, Is.EqualTo(3));

            var afterWinter = _tracker.Refresh(winterUpdate.State, winterUpdate.Profile, ChallengeScheduleTests.Utc(2027, 3, 1));
            Assert.That(afterWinter.Entries.Select(e => e.Id), Is.EqualTo(_dailyAndWeeklyIds), "no season between seasons");
        }

        [Test]
        public void AProfileBelowTheStartCountsFromZero()
        {
            var state = _tracker.Refresh(ChallengeState.Empty, new PlayerProfile(0, 40, 3, 9, 4, 6), _sunday);

            var progress = _tracker.Progress(state, PlayerProfile.Empty, _sunday);

            Assert.That(progress.Select(p => p.Current), Is.EqualTo(_zeroes));
        }

        [Test]
        public void AChallengeLeftOutOfTheSpecIsDropped()
        {
            var saved = new ChallengeState(new[]
            {
                new ChallengeEntry("retired", "daily:2026-11-29", 0, false),
                new ChallengeEntry("daily-kills", "daily:2026-11-29", 7, true),
            });

            var state = _tracker.Refresh(saved, new PlayerProfile(0, 40, 3, 9, 4, 6), _sunday);

            Assert.That(state.Find("retired", "daily:2026-11-29"), Is.Null);
            Assert.That(state.Entries[0], Is.SameAs(saved.Entries[1]), "the saved start and completion are kept");
        }

        [Test]
        public void TheLedgerPaysARewardWithoutChangingTheRecord()
        {
            var ledger = new ProgressionLedger(_progression);
            var before = new PlayerProfile(90, 4, 2, 3, 1, 5);

            var award = ledger.RecordReward(before, 10);

            Assert.That(award.Profile, Is.EqualTo(new PlayerProfile(100, 4, 2, 3, 1, 5)));
            Assert.That(award.Xp, Is.EqualTo(10));
            Assert.That(award.LeveledUp, Is.True);
            Assert.That(ledger.RecordReward(new PlayerProfile(int.MaxValue - 1, 0, 0, 0, 0), 500).Profile.Xp, Is.EqualTo(int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.RecordReward(before, -1));
            Assert.Throws<ArgumentNullException>(() => ledger.RecordReward(null, 1));
        }

        [Test]
        public void NullArgumentsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new ChallengeTracker(null, new ProgressionLedger(_progression)));
            Assert.Throws<ArgumentNullException>(() => new ChallengeTracker(_spec, null));
            Assert.Throws<ArgumentNullException>(() => _tracker.Refresh(null, PlayerProfile.Empty, _sunday));
            Assert.Throws<ArgumentNullException>(() => _tracker.Record(ChallengeState.Empty, null, PlayerProfile.Empty, _sunday));
            Assert.Throws<ArgumentNullException>(() => _tracker.Record(ChallengeState.Empty, PlayerProfile.Empty, null, _sunday));
        }
    }
}

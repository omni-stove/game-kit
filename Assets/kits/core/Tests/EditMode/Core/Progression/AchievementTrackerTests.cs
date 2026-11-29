using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    // 期待値は AchievementSpec.Default (first-blood キル 1・veteran 試合 25・victor 勝ち 10) から出す。
    public sealed class AchievementTrackerTests
    {
        private const string _captures = "captures";
        private const string _laps = "laps";

        private static readonly string[] _capturesOnly = { _captures };
        private static readonly string[] _capturesTwiceAndLaps = { _captures, _laps, _captures };
        private static readonly string[] _killsOnly = { PlayerStat.Kills };
        private static readonly string[] _blankOnly = { " " };
        private static readonly string[] _nullOnly = { null };
        private static readonly string[] _flagRunner = { "flag-runner" };

        private static readonly string[] _unlockedInOrder = { "old-event", "first-blood", "veteran", "victor" };
        private static readonly string[] _newlyUnlockedInOrder = { "first-blood", "veteran", "victor" };
        private static readonly string[] _firstBlood = { "first-blood" };
        private static readonly string[] _oldEvent = { "old-event" };
        private static readonly string[] _survivorAndRemoved = { "survivor", "removed" };
        private static readonly string[] _defaultIds = { "first-blood", "veteran", "victor" };

        private readonly AchievementTracker _tracker = new AchievementTracker(AchievementSpec.Default);

        private static Dictionary<string, int> Stats(params (string id, int count)[] counts)
        {
            var stats = new Dictionary<string, int>();
            foreach (var (id, count) in counts)
            {
                stats.Add(id, count);
            }

            return stats;
        }

        [Test]
        public void TheDefaultAchievementsOnlyUseStatsEveryGenreHas()
        {
            var ids = new List<string>();
            foreach (var achievement in AchievementSpec.Default.Achievements)
            {
                ids.Add(achievement.Id);
                Assert.That(PlayerStat.IsBuiltIn(achievement.Stat), Is.True, achievement.Id);
            }

            Assert.That(ids, Is.EqualTo(_defaultIds));
        }

        [Test]
        public void EachStatIsReadFromTheProfileById()
        {
            var profile = new PlayerProfile(0, 9, 8, 7, 6, 5, Stats((_captures, 4), (_laps, 3)), 0, null);

            Assert.That(AchievementTracker.CountOf(profile, PlayerStat.Kills), Is.EqualTo(9));
            Assert.That(AchievementTracker.CountOf(profile, PlayerStat.Deaths), Is.EqualTo(8));
            Assert.That(AchievementTracker.CountOf(profile, PlayerStat.MatchesPlayed), Is.EqualTo(7));
            Assert.That(AchievementTracker.CountOf(profile, PlayerStat.MatchesWon), Is.EqualTo(6));
            Assert.That(AchievementTracker.CountOf(profile, PlayerStat.Assists), Is.EqualTo(5));
            Assert.That(AchievementTracker.CountOf(profile, _captures), Is.EqualTo(4));
            Assert.That(AchievementTracker.CountOf(profile, _laps), Is.EqualTo(3));
            Assert.That(AchievementTracker.CountOf(profile, "never-counted"), Is.Zero);
            Assert.Throws<ArgumentException>(() => AchievementTracker.CountOf(profile, " "));
            Assert.Throws<ArgumentNullException>(() => AchievementTracker.CountOf(null, PlayerStat.Kills));
        }

        [Test]
        public void RecordStatsAddsOneToEachIdOnce()
        {
            var one = AchievementTracker.RecordStats(PlayerProfile.Empty, _capturesOnly);
            var both = AchievementTracker.RecordStats(one, _capturesTwiceAndLaps);

            Assert.That(one.CountOf(_captures), Is.EqualTo(1));
            Assert.That(one.CountOf(_laps), Is.Zero);
            Assert.That(both.CountOf(_captures), Is.EqualTo(2), "an id listed twice for one event is counted once");
            Assert.That(both.CountOf(_laps), Is.EqualTo(1));
            Assert.That(both.Kills, Is.Zero, "the kill itself is counted by the progression ledger");
            Assert.That(AchievementTracker.RecordStats(one, Array.Empty<string>()), Is.SameAs(one));
        }

        [Test]
        public void RecordStatsStopsAtTheLimit()
        {
            var full = new PlayerProfile(0, 0, 0, 0, 0, 0, Stats((_captures, int.MaxValue)), 0, null);

            Assert.That(AchievementTracker.RecordStats(full, _capturesOnly).CountOf(_captures), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void RecordStatsRefusesTheStatsTheLedgerCountsAndBlankIds()
        {
            Assert.Throws<ArgumentException>(() => AchievementTracker.RecordStats(PlayerProfile.Empty, _killsOnly));
            Assert.Throws<ArgumentException>(() => AchievementTracker.RecordStats(PlayerProfile.Empty, _blankOnly));
            Assert.Throws<ArgumentException>(() => AchievementTracker.RecordStats(PlayerProfile.Empty, _nullOnly));
        }

        [Test]
        public void ThePlayTimeAddsTheWholeSecondsAndStopsAtTheLimit()
        {
            var profile = PlayerProfile.Empty.WithPlaySeconds(100);

            Assert.That(AchievementTracker.RecordPlayTime(profile, 59.9).PlaySeconds, Is.EqualTo(159));
            Assert.That(AchievementTracker.RecordPlayTime(profile, 0.5), Is.SameAs(profile));
            Assert.That(AchievementTracker.RecordPlayTime(PlayerProfile.Empty.WithPlaySeconds(int.MaxValue - 1), 10).PlaySeconds, Is.EqualTo(int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => AchievementTracker.RecordPlayTime(profile, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => AchievementTracker.RecordPlayTime(profile, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => AchievementTracker.RecordPlayTime(profile, double.PositiveInfinity));
        }

        [Test]
        public void ReachingTheTargetUnlocksTheAchievement()
        {
            var unlocked = new List<AchievementDefinition>();

            var before = _tracker.Unlock(PlayerProfile.Empty, unlocked);
            Assert.That(before, Is.SameAs(PlayerProfile.Empty));
            Assert.That(unlocked, Is.Empty);

            var after = _tracker.Unlock(new PlayerProfile(100, 1, 0, 0, 0), unlocked);

            Assert.That(after.Achievements, Is.EqualTo(_firstBlood));
            Assert.That(unlocked.Count, Is.EqualTo(1));
            Assert.That(unlocked[0].Id, Is.EqualTo("first-blood"));
        }

        [Test]
        public void AnAchievementOnAStatTheGameCountsUnlocksFromItsCount()
        {
            var tracker = new AchievementTracker(new AchievementSpec(new[]
            {
                new AchievementDefinition("flag-runner", "a.flag-runner", "a.flag-runner.text", _captures, 2),
            }));
            var unlocked = new List<AchievementDefinition>();

            var once = tracker.Unlock(AchievementTracker.RecordStats(PlayerProfile.Empty, _capturesOnly), unlocked);
            Assert.That(once.Achievements, Is.Empty);

            var twice = tracker.Unlock(AchievementTracker.RecordStats(once, _capturesOnly), unlocked);
            Assert.That(twice.HasAchievement("flag-runner"), Is.True);
            Assert.That(unlocked.ConvertAll(a => a.Id), Is.EqualTo(_flagRunner));
        }

        [Test]
        public void AnUnlockedAchievementIsNotUnlockedAgain()
        {
            var unlocked = new List<AchievementDefinition>();
            var profile = new PlayerProfile(0, 5, 0, 0, 0, 0, null, 0, _firstBlood);

            var next = _tracker.Unlock(profile, unlocked);

            Assert.That(next, Is.SameAs(profile));
            Assert.That(unlocked, Is.Empty);
        }

        [Test]
        public void SeveralAchievementsUnlockTogetherInTheSpecOrder()
        {
            var unlocked = new List<AchievementDefinition>();
            var profile = new PlayerProfile(0, 1, 0, 25, 10, 0, null, 0, _oldEvent);

            var next = _tracker.Unlock(profile, unlocked);

            Assert.That(next.Achievements, Is.EqualTo(_unlockedInOrder));
            Assert.That(unlocked.ConvertAll(a => a.Id), Is.EqualTo(_newlyUnlockedInOrder));
        }

        [Test]
        public void TheProgressFollowsTheSpecAndKeepsUnlockedAchievementsDone()
        {
            var tracker = new AchievementTracker(new AchievementSpec(new[]
            {
                new AchievementDefinition("lapper", "a.lapper", "a.lapper.text", _laps, 20),
                new AchievementDefinition("survivor", "a.survivor", "a.survivor.text", PlayerStat.Deaths, 100, hidden: true),
            }));
            var profile = new PlayerProfile(0, 30, 3, 0, 0, 0, Stats((_laps, 5)), 0, _survivorAndRemoved);

            var progress = tracker.Progress(profile);

            Assert.That(progress, Is.EqualTo(new[]
            {
                new AchievementProgress("lapper", 5, 20, false),
                new AchievementProgress("survivor", 3, 100, true),
            }));
            Assert.That(progress[0].Fraction, Is.EqualTo(0.25f));
            Assert.That(progress[1].Fraction, Is.EqualTo(1f), "an achievement unlocked before the target was raised stays done");
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new AchievementTracker(null));
            Assert.Throws<ArgumentNullException>(() => AchievementTracker.RecordStats(null, _capturesOnly));
            Assert.Throws<ArgumentNullException>(() => AchievementTracker.RecordStats(PlayerProfile.Empty, null));
            Assert.Throws<ArgumentNullException>(() => AchievementTracker.RecordPlayTime(null, 1));
            Assert.Throws<ArgumentNullException>(() => _tracker.Unlock(null, new List<AchievementDefinition>()));
            Assert.Throws<ArgumentNullException>(() => _tracker.Unlock(PlayerProfile.Empty, null));
            Assert.Throws<ArgumentNullException>(() => _tracker.Progress(null));
        }

        [Test]
        public void TheLogLinesShowTheSpecTheUnlockAndThePlayTime()
        {
            Assert.That(AchievementLog.Configured(AchievementSpec.Default), Is.EqualTo("[Achievement] configured achievements=3"));
            Assert.That(
                AchievementLog.Unlocked(AchievementSpec.Default.Find("veteran")),
                Is.EqualTo("[Achievement] unlocked id=veteran stat=matches-played target=25"));
            Assert.That(AchievementLog.PlayTime(95, 3695), Is.EqualTo("[Achievement] play time +95s total=3695s"));
            Assert.Throws<ArgumentNullException>(() => AchievementLog.Configured(null));
            Assert.Throws<ArgumentNullException>(() => AchievementLog.Unlocked(null));
        }
    }
}

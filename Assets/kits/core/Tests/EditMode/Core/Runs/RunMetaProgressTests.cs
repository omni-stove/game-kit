using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunMetaProgressTests
    {
        private static readonly string[] _both = { RunFixture.Merchant, RunFixture.Relics };
        private static readonly string[] _ghost = { "ghost" };

        [Test]
        public void PointsOpenUnlocksInTheOrderOfTheirPrerequisites()
        {
            var meta = new RunMetaProgress(RunFixture.Spec());

            Assert.That(meta.Points, Is.Zero);
            Assert.That(meta.Unlock(RunFixture.Merchant), Is.EqualTo(RunUnlockRefusal.NotEnoughPoints));
            meta.AddPoints(4);
            Assert.That(meta.Unlock(RunFixture.Merchant), Is.EqualTo(RunUnlockRefusal.NotEnoughPoints));
            meta.AddPoints(96);
            Assert.That(meta.Unlock(RunFixture.Relics), Is.EqualTo(RunUnlockRefusal.MissingPrerequisite));
            Assert.That(meta.Unlock(RunFixture.Merchant), Is.EqualTo(RunUnlockRefusal.None));
            Assert.That(meta.Points, Is.EqualTo(95));
            Assert.That(meta.Unlock(RunFixture.Merchant), Is.EqualTo(RunUnlockRefusal.AlreadyUnlocked));
            Assert.That(meta.Unlock(RunFixture.Relics), Is.EqualTo(RunUnlockRefusal.None));
            Assert.That(meta.Points, Is.EqualTo(85));
            Assert.That(meta.Unlock("ghost"), Is.EqualTo(RunUnlockRefusal.UnknownUnlock));
            Assert.That(meta.Unlocked.Ids, Is.EqualTo(_both));
            Assert.That(meta.IsUnlocked(RunFixture.Relics), Is.True);
        }

        [Test]
        public void ARefusedUnlockKeepsThePoints()
        {
            var meta = new RunMetaProgress(RunFixture.Spec(), 9);

            Assert.That(meta.CheckUnlock(RunFixture.Relics), Is.EqualTo(RunUnlockRefusal.MissingPrerequisite));
            meta.Unlock(RunFixture.Relics);

            Assert.That(meta.Points, Is.EqualTo(9));
            Assert.That(meta.Unlocked.Ids, Is.Empty);
        }

        [Test]
        public void PointsStopAtTheLimitAndCannotBeTakenAway()
        {
            var meta = new RunMetaProgress(RunFixture.Spec(), int.MaxValue - 1);

            meta.AddPoints(10);

            Assert.That(meta.Points, Is.EqualTo(int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => meta.AddPoints(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunMetaProgress(RunFixture.Spec(), -1));
        }

        [Test]
        public void AnUnlockOpensItsRewardAndRoomKindInTheNextRun()
        {
            var spec = RunFixture.Spec();
            var meta = new RunMetaProgress(spec, 15);
            var before = RunState.Start(spec, 4, meta);

            meta.Unlock(RunFixture.Merchant);
            meta.Unlock(RunFixture.Relics);
            var after = RunState.Start(spec, 4, meta);

            Assert.That(before.Grant("crown"), Is.EqualTo(RunRefusal.Locked));
            Assert.That(after.Grant("crown"), Is.EqualTo(RunRefusal.None));
            Assert.That(
                Enumerable.Range(0, 100).Sum(seed => RunState.Start(spec, seed, meta).Map.Rooms.Count(room => room.Kind == "shop")),
                Is.GreaterThan(0));
        }

        [Test]
        public void TheSavedTextIsWrittenInAFixedFormAndReadBack()
        {
            var spec = RunFixture.Spec();
            var meta = new RunMetaProgress(spec, 100);
            meta.Unlock(RunFixture.Merchant);
            meta.Unlock(RunFixture.Relics);

            var saved = RunMetaSave.ToJson(meta);
            var loaded = RunMetaSave.FromJson(spec, saved, out var problem);

            Assert.That(saved, Is.EqualTo("{\"version\":1,\"points\":85,\"unlocks\":[\"merchant\",\"relics\"]}"));
            Assert.That(problem, Is.Null);
            Assert.That(loaded.Points, Is.EqualTo(85));
            Assert.That(loaded.Unlocked.Ids, Is.EqualTo(_both));
            Assert.That(RunMetaSave.ToJson(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = "{\"version\":1,\"points\":85,\"unlocks\":[\"merchant\",\"relics\"]}";

            var loaded = RunMetaSave.FromJson(RunFixture.Spec(), saved, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(RunMetaSave.ToJson(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerSaveIsRefusedWithTheVersionInTheProblem()
        {
            var loaded = RunMetaSave.FromJson(RunFixture.Spec(), "{\"version\":2,\"points\":0,\"unlocks\":[]}", out var problem);

            Assert.That(loaded, Is.Null);
            Assert.That(problem, Is.EqualTo("the saved unlocks have an unknown version: version 2 is newer than the current version 1"));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("{\"version\":2,\"points\":0,\"unlocks\":[]}")]
        [TestCase("{\"version\":1,\"points\":-1,\"unlocks\":[]}")]
        [TestCase("{\"version\":1,\"unlocks\":[]}")]
        [TestCase("{\"version\":1,\"points\":0}")]
        [TestCase("{\"version\":1,\"points\":0,\"unlocks\":[\"ghost\"]}")]
        [TestCase("{\"version\":1,\"points\":0,\"unlocks\":[3]}")]
        public void ABrokenSaveIsRefusedWithAProblem(string text)
        {
            var loaded = RunMetaSave.FromJson(RunFixture.Spec(), text, out var problem);

            Assert.That(loaded, Is.Null);
            Assert.That(problem, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void AnUnknownUnlockIsRefusedInCode()
        {
            var e = Assert.Throws<ArgumentException>(() => new RunMetaProgress(RunFixture.Spec(), 0, _ghost));

            Assert.That(e.ParamName, Is.EqualTo("unlocked"));
        }
    }
}

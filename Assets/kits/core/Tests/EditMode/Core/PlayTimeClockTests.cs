using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PlayTimeClockTests
    {
        [Test]
        public void AddsTheGivenElapsedTime()
        {
            var clock = new PlayTimeClock();

            clock.Advance(0.5);
            clock.Advance(1.25);

            Assert.That(clock.TotalSeconds, Is.EqualTo(1.75));
            Assert.That(clock.WholeSeconds, Is.EqualTo(1));
        }

        [Test]
        public void TimeWhilePausedIsNotCounted()
        {
            var clock = new PlayTimeClock();

            clock.Advance(10);
            clock.Pause();
            clock.Advance(30);
            clock.Advance(5);
            clock.Resume();
            clock.Advance(2);

            Assert.That(clock.TotalSeconds, Is.EqualTo(12));
            Assert.That(clock.IsPaused, Is.False);
        }

        [Test]
        public void PausingTwiceNeedsOnlyOneResume()
        {
            var clock = new PlayTimeClock();

            clock.Pause();
            clock.Pause();
            clock.Resume();
            clock.Advance(3);

            Assert.That(clock.TotalSeconds, Is.EqualTo(3));
        }

        [Test]
        public void StartsFromASavedPlayTime()
        {
            var clock = new PlayTimeClock(3725);

            clock.Advance(4.5);

            Assert.That(clock.TotalSeconds, Is.EqualTo(3729.5));
            Assert.That(clock.WholeSeconds, Is.EqualTo(3729));
        }

        [Test]
        public void RestoreReplacesTheTotalAndKeepsThePause()
        {
            var clock = new PlayTimeClock(100);
            clock.Pause();

            clock.Restore(7);
            clock.Advance(1);

            Assert.That(clock.TotalSeconds, Is.EqualTo(7));
            Assert.That(clock.IsPaused, Is.True);
        }

        [Test]
        public void WholeSecondsStopsAtTheLargestInt()
        {
            var clock = new PlayTimeClock(int.MaxValue + 10.0);

            Assert.That(clock.WholeSeconds, Is.EqualTo(int.MaxValue));
        }

        [TestCase(-0.001)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void RefusesElapsedTimeThatIsNotAFiniteNonNegativeValue(double seconds)
        {
            var clock = new PlayTimeClock(5);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Restore(seconds));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayTimeClock(seconds));
            Assert.That(clock.TotalSeconds, Is.EqualTo(5));
        }

        [Test]
        public void ThePlayTimeGoesIntoTheSlotInfo()
        {
            var clock = new PlayTimeClock();
            clock.Advance(61.9);
            clock.Pause();
            clock.Advance(600);

            var info = new SaveSlotInfo(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc), clock.WholeSeconds, string.Empty);
            var read = SaveSlotInfoJson.FromJson(SaveSlotInfoJson.ToJson(info));

            Assert.That(read.PlayTimeSeconds, Is.EqualTo(61));
        }
    }
}

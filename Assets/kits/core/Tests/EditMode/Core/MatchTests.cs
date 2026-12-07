using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class MatchTests
    {
        [Test]
        public void TickCountsDownAndLosesWhenTimeRunsOut()
        {
            var match = new Match(5f, 1, 0);
            match.Start();

            match.Tick(2f);
            Assert.That(match.RemainingSeconds, Is.EqualTo(3f));
            Assert.That(match.State, Is.EqualTo(GameModeState.Playing));

            match.Tick(3f);
            Assert.That(match.RemainingSeconds, Is.Zero);
            Assert.That(match.Result, Is.EqualTo(MatchOutcome.Lost));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TickRejectsANegativeOrNonFiniteDeltaAndKeepsTheClock(float deltaSeconds)
        {
            var match = new Match(5f, 1, 0);
            match.Start();

            Assert.Throws<ArgumentOutOfRangeException>(() => match.Tick(deltaSeconds));
            Assert.That(match.RemainingSeconds, Is.EqualTo(5f));
            Assert.That(match.State, Is.EqualTo(GameModeState.Playing));
        }

        [Test]
        public void AMatchWithoutATimeLimitStillRejectsAnInfiniteDelta()
        {
            var match = new Match(float.PositiveInfinity, 1, 0);
            match.Start();

            Assert.That(match.HasTimeLimit, Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => match.Tick(float.PositiveInfinity));
        }
    }
}

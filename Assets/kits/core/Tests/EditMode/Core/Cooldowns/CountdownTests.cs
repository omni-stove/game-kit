using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CountdownTests
    {
        [Test]
        public void DoesNotRunBeforeStarting()
        {
            var countdown = new Countdown(2f);

            Assert.That(countdown.Seconds, Is.EqualTo(2f));
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(0f));
            Assert.That(countdown.Tick(5f), Is.False);
        }

        [Test]
        public void FiresOnceOnTheTickThatReachesZero()
        {
            var countdown = new Countdown(2f);
            countdown.Start();

            Assert.That(countdown.Tick(1.5f), Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(countdown.Tick(0.5f), Is.True);
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(0f));
            Assert.That(countdown.Tick(1f), Is.False);
        }

        [Test]
        public void AnOvershootingTickLeavesNoNegativeRemainder()
        {
            var countdown = new Countdown(1f);
            countdown.Start();

            Assert.That(countdown.Tick(3f), Is.True);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void ZeroSecondsFiresOnTheNextTick()
        {
            var countdown = new Countdown(0f);
            countdown.Start();

            Assert.That(countdown.IsRunning, Is.True);
            Assert.That(countdown.Tick(0f), Is.True);
        }

        [Test]
        public void StartingAgainRestartsAndCancelStops()
        {
            var countdown = new Countdown(3f);
            countdown.Start();
            countdown.Tick(2f);

            countdown.Start();
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(3f));

            countdown.Cancel();
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(0f));
            Assert.That(countdown.Tick(10f), Is.False);
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RejectsBadSecondsAndDeltas(float bad)
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new Countdown(bad)).ParamName, Is.EqualTo("seconds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new Countdown(1f).Tick(bad)).ParamName, Is.EqualTo("deltaSeconds"));
        }

        [Test]
        public void TheRespawnCountdownAndThePickupRespawnCountTheSameWay()
        {
            var respawn = new RespawnCountdown(2f);
            var pickup = new PickupRespawn(2f);
            var countdown = new Countdown(2f);
            respawn.Start();
            pickup.Collect();
            countdown.Start();

            foreach (var delta in new[] { 0.5f, 1f, 0.25f, 0.25f, 1f })
            {
                var fired = countdown.Tick(delta);

                Assert.That(respawn.Tick(delta), Is.EqualTo(fired));
                Assert.That(pickup.Tick(delta), Is.EqualTo(fired));
                Assert.That(respawn.RemainingSeconds, Is.EqualTo(countdown.RemainingSeconds));
                Assert.That(pickup.RemainingSeconds ?? 0f, Is.EqualTo(countdown.RemainingSeconds));
            }
        }
    }
}

using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DrowningClockTests
    {
        private static readonly BreathTuning _short = new BreathTuning(breathSeconds: 2f, drownDamage: 10, drownIntervalSeconds: 1f);

        [Test]
        public void NoDamageWhileTheBreathLasts()
        {
            var clock = new DrowningClock(_short);

            Assert.That(clock.Tick(true, 1.5f), Is.EqualTo(0));
            Assert.That(clock.BreathLeft, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(clock.BreathFraction, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(clock.IsOutOfBreath, Is.False);
        }

        [Test]
        public void RunningOutOfBreathDamagesAtOnceAndThenEveryInterval()
        {
            var clock = new DrowningClock(_short);

            Assert.That(clock.Tick(true, 2f), Is.EqualTo(10), "the breath runs out");
            Assert.That(clock.IsOutOfBreath, Is.True);
            Assert.That(clock.BreathLeft, Is.EqualTo(0f));
            Assert.That(clock.Tick(true, 0.5f), Is.EqualTo(0));
            Assert.That(clock.Tick(true, 0.5f), Is.EqualTo(10), "one interval later");
            Assert.That(clock.Tick(true, 2f), Is.EqualTo(20), "a long frame deals every interval it passed");
        }

        [Test]
        public void SurfacingRefillsTheBreath()
        {
            var clock = new DrowningClock(_short);
            clock.Tick(true, 3f);

            Assert.That(clock.Tick(false, 0.1f), Is.EqualTo(0));
            Assert.That(clock.BreathLeft, Is.EqualTo(2f));
            Assert.That(clock.Tick(true, 1.5f), Is.EqualTo(0), "the breath starts again in full");
            Assert.That(clock.Tick(true, 0.5f), Is.EqualTo(10));
        }

        [Test]
        public void ZeroDrownDamageNeverDamages()
        {
            var clock = new DrowningClock(new BreathTuning(breathSeconds: 1f, drownDamage: 0));

            Assert.That(clock.Tick(true, 10f), Is.EqualTo(0));
            Assert.That(clock.IsOutOfBreath, Is.True);
        }

        [Test]
        public void ChangingTheTuningUsesTheNewBreath()
        {
            var clock = new DrowningClock(_short);
            clock.Tick(true, 1f);

            clock.Tuning = new BreathTuning(breathSeconds: 1f, drownDamage: 7);

            Assert.That(clock.Tick(true, 0f), Is.EqualTo(7));
        }

        [Test]
        public void ChangingTheTuningNeverReturnsNegativeDamage()
        {
            var clock = new DrowningClock(_short);
            clock.Tick(true, 2f);
            clock.Tick(true, 3f);

            clock.Tuning = new BreathTuning(breathSeconds: 10f, drownDamage: 10, drownIntervalSeconds: 1f);

            Assert.That(clock.Tick(true, 6f), Is.EqualTo(20), "11 seconds under, one second past the new breath");
        }

        [Test]
        public void ADayLongFrameCapsTheDamageAtTheIntRange()
        {
            var clock = new DrowningClock(new BreathTuning(breathSeconds: 1f, drownDamage: int.MaxValue, drownIntervalSeconds: 1f));

            Assert.That(clock.Tick(true, 100f), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            var clock = new DrowningClock(_short);

            Assert.Throws<ArgumentNullException>(() => new DrowningClock(null));
            Assert.Throws<ArgumentNullException>(() => clock.Tuning = null);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Tick(true, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Tick(true, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Tick(true, float.PositiveInfinity));
        }

        [Test]
        public void BreathTuningRejectsBadValuesAndKeepsItsDefaults()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BreathTuning(breathSeconds: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BreathTuning(drownDamage: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BreathTuning(drownIntervalSeconds: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BreathTuning(drownIntervalSeconds: float.NaN));
            Assert.That(BreathTuning.Default.BreathSeconds, Is.EqualTo(15f));
            Assert.That(BreathTuning.Default.DrownDamage, Is.EqualTo(10));
            Assert.That(BreathTuning.Default.DrownIntervalSeconds, Is.EqualTo(1f));
        }

        [Test]
        public void AWaterBoxContainsItsFacesAndKeepsItsSurfaceInside()
        {
            var box = new WaterBox(new Vector3(0f, 0f, 0f), new Vector3(2f, 3f, 2f), 2f);

            Assert.That(box.Contains(new Vector3(1f, 1f, 1f)), Is.True);
            Assert.That(box.Contains(new Vector3(0f, 0f, 0f)), Is.True, "the faces count as inside");
            Assert.That(box.Contains(new Vector3(2f, 3f, 2f)), Is.True);
            Assert.That(box.Contains(new Vector3(2.01f, 1f, 1f)), Is.False);
            Assert.That(box.Contains(new Vector3(1f, -0.01f, 1f)), Is.False);
            Assert.Throws<ArgumentException>(() => new WaterBox(new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 1f), 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterBox(Vector3.Zero, Vector3.One, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterBox(Vector3.Zero, Vector3.One, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterBox(new Vector3(float.NaN, 0f, 0f), Vector3.One, 0.5f));
        }

        [Test]
        public void WaterBoxesWithTheSameCornersAndSurfaceAreEqual()
        {
            var a = new WaterBox(Vector3.Zero, Vector3.One, 0.5f);
            var b = new WaterBox(Vector3.Zero, Vector3.One, 0.5f);
            var c = new WaterBox(Vector3.Zero, Vector3.One, 0.75f);

            Assert.That(a == b, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(a != c, Is.True);
            Assert.That(a.Equals((object)c), Is.False);
        }
    }
}

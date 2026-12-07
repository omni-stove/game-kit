using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DrowningClockTests
    {
        [Test]
        public void TheSwimBreathDrivesTheCoreClock()
        {
            var swim = new SwimTuning(breathSeconds: 2f, drownDamage: 10, drownIntervalSeconds: 1f);
            var clock = new DrowningClock(swim.Breath);

            Assert.That(clock.Tick(true, 1.5f), Is.EqualTo(0));
            Assert.That(clock.Tick(true, 0.5f), Is.EqualTo(10), "the breath runs out");
            Assert.That(clock.Tick(true, 1f), Is.EqualTo(10), "one interval later");
        }

        [Test]
        public void SwimTuningPassesItsDrownValuesToTheBreath()
        {
            var swim = new SwimTuning(breathSeconds: 4f, drownDamage: 3, drownIntervalSeconds: 0.5f);

            Assert.That(swim.Breath.BreathSeconds, Is.EqualTo(4f));
            Assert.That(swim.Breath.DrownDamage, Is.EqualTo(3));
            Assert.That(swim.Breath.DrownIntervalSeconds, Is.EqualTo(0.5f));
            Assert.That(swim.BreathSeconds, Is.EqualTo(4f));
            Assert.That(swim.DrownDamage, Is.EqualTo(3));
            Assert.That(swim.DrownIntervalSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void SwimTuningRejectsBadDrownValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SwimTuning(breathSeconds: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SwimTuning(drownDamage: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SwimTuning(drownIntervalSeconds: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SwimTuning(drownIntervalSeconds: float.NaN));
            Assert.That(SwimTuning.Default.BreathSeconds, Is.EqualTo(15f));
            Assert.That(SwimTuning.Default.DrownDamage, Is.EqualTo(10));
            Assert.That(SwimTuning.Default.DrownIntervalSeconds, Is.EqualTo(1f));
        }
    }
}

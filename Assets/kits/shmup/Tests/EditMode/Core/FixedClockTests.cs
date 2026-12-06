using System;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class FixedClockTests
    {
        [Test]
        public void OneFrameOfASixtiethIsOneStep()
        {
            var clock = new FixedClock(1f / 60f);

            Assert.That(clock.Advance(1d / 60d), Is.EqualTo(1));
        }

        [Test]
        public void ShortFramesAddUpToAStep()
        {
            var clock = new FixedClock(1f / 60f);

            Assert.That(clock.Advance(0.008d), Is.Zero);
            Assert.That(clock.Advance(0.009d), Is.EqualTo(1));
        }

        [Test]
        public void ALongStallIsCutAtTheLimitAndNotCaughtUpLater()
        {
            var clock = new FixedClock(1f / 60f, 5);

            Assert.That(clock.Advance(1d), Is.EqualTo(5));
            Assert.That(clock.Advance(0d), Is.Zero);
        }

        [Test]
        public void ANegativeElapsedTimeIsRefused()
        {
            var clock = new FixedClock();

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1d));
        }
    }
}

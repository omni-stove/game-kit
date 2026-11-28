using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class InterpolationClockTests
    {
        // float は 2^24 より上の奇数も小数部も表せないので、そこを越えた奇数の tick で確かめる。
        private const int _lateTick = (1 << 24) + 1;

        private const float _tickSeconds = 1f / 60f;

        [Test]
        public void TheClockStartsTwoTicksBehindFollowsWithoutPassingTheNewestAndJumpsAfterALongGap()
        {
            var clock = new InterpolationClock(60);
            Assert.That(clock.HasStarted, Is.False);
            clock.Advance(0f, 100);
            Assert.That(clock.HasStarted, Is.True);
            Assert.That(clock.RenderTick, Is.EqualTo(98f));

            for (var tick = 101; tick <= 160; tick++)
            {
                clock.Advance(_tickSeconds, tick);
            }

            Assert.That(clock.RenderTick, Is.InRange(158f, 160f), "it stays behind the newest tick it has");

            clock.Advance(_tickSeconds, 400);
            Assert.That(clock.RenderTick, Is.EqualTo(398f));
        }

        [Test]
        public void TheClockKeepsAdvancingEveryFramePastTheFloatRange()
        {
            const float frameSeconds = 1f / 144f;
            var clock = new InterpolationClock(60);
            clock.Advance(0f, _lateTick + 2);
            Assert.That(clock.RenderTick, Is.EqualTo(16777217d));

            clock.Advance(frameSeconds, _lateTick + 2);
            Assert.That(clock.RenderTick, Is.EqualTo(16777217d + ((double)frameSeconds * 60d)).Within(1e-9d));

            var previous = clock.RenderTick;
            for (var frame = 0; frame < 3; frame++)
            {
                clock.Advance(frameSeconds, _lateTick + 2);
                Assert.That(clock.RenderTick, Is.GreaterThan(previous), "frame " + frame);
                Assert.That(clock.RenderTick - previous, Is.InRange(0.3d, 0.5d), "frame " + frame);
                previous = clock.RenderTick;
            }

            Assert.That(clock.RenderTick, Is.InRange(16777218d, 16777219d), "it stays behind the newest tick it has");
        }

        [Test]
        public void TheDelayIsTheConfiguredOne()
        {
            var clock = new InterpolationClock(30, 5f);
            clock.Advance(0f, 100);

            Assert.That(InterpolationClock.DefaultDelayTicks, Is.EqualTo(2f));
            Assert.That(clock.TickRate, Is.EqualTo(30));
            Assert.That(clock.DelayTicks, Is.EqualTo(5f));
            Assert.That(clock.RenderTick, Is.EqualTo(95d));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ATickRateThatIsNotPositiveIsRejected(int tickRate)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClock(tickRate));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ADelayOrAFrameTimeBelowZeroOrNotFiniteIsRejected(float value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClock(60, value));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClock(60).Advance(value, 10));
        }
    }
}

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

        [Test]
        public void TheDefaultSettingsKeepTheCatchUpAndTheJump()
        {
            var settings = InterpolationClockSettings.Default;

            Assert.That(settings.DelayTicks, Is.EqualTo(2f));
            Assert.That(settings.CatchUpGain, Is.EqualTo(0.1f));
            Assert.That(settings.MaxCatchUp, Is.EqualTo(0.2f));
            Assert.That(settings.MaxDriftSeconds, Is.EqualTo(0.5f));
            Assert.That(new InterpolationClock(60).Settings.CatchUpGain, Is.EqualTo(0.1f));
        }

        [Test]
        public void TheClockCatchesUpAtTheConfiguredRate()
        {
            var clock = new InterpolationClock(60, new InterpolationClockSettings(delayTicks: 2f, catchUpGain: 0.5f, maxCatchUp: 0.5f));
            clock.Advance(0f, 100);

            // 狙いは 101 - 2 = 99 で 1 tick 遅れているので、速さは 1 + 1 * 0.5 倍になる。
            clock.Advance(_tickSeconds, 101);

            Assert.That(clock.RenderTick, Is.EqualTo(99.5d).Within(1e-5d));
        }

        [Test]
        public void TheCatchUpIsCappedByTheConfiguredMaximum()
        {
            var clock = new InterpolationClock(60, new InterpolationClockSettings(delayTicks: 2f, catchUpGain: 1f, maxCatchUp: 0.25f, maxDriftSeconds: 1f));
            clock.Advance(0f, 100);

            clock.Advance(_tickSeconds, 110);

            Assert.That(clock.RenderTick, Is.EqualTo(99.25d).Within(1e-5d));
        }

        [Test]
        public void TheClockJumpsOnceTheConfiguredDriftIsPassed()
        {
            var settings = new InterpolationClockSettings(maxDriftSeconds: 0.1f);
            var clock = new InterpolationClock(60, settings);
            clock.Advance(0f, 100);

            clock.Advance(0f, 106);
            Assert.That(clock.RenderTick, Is.EqualTo(98d), "6 ticks off stays within 0.1 s at 60Hz");

            clock.Advance(0f, 108);
            Assert.That(clock.RenderTick, Is.EqualTo(106d));
        }

        [Test]
        public void SettingsOutOfRangeAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new InterpolationClock(60, (InterpolationClockSettings)null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClockSettings(catchUpGain: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClockSettings(catchUpGain: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClockSettings(maxCatchUp: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClockSettings(maxCatchUp: 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClockSettings(maxDriftSeconds: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InterpolationClockSettings(maxDriftSeconds: float.PositiveInfinity));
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

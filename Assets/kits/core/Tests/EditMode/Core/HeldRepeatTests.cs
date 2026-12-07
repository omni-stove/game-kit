using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    // 待ちと間隔は 2 進で割り切れる値にし、足し引きの丸めで 1 フレームずれないようにする。
    public sealed class HeldRepeatTests
    {
        [Test]
        public void TheDefaultsAreUsedWhenNothingIsGiven()
        {
            var repeat = new HeldRepeat();

            Assert.That(repeat.DelaySeconds, Is.EqualTo(0.35f));
            Assert.That(repeat.IntervalSeconds, Is.EqualTo(0.08f));
            Assert.That(repeat.IsHeld, Is.False);
        }

        [Test]
        public void TheGivenTimingIsKept()
        {
            var repeat = new HeldRepeat(0.75f, 0.5f);

            Assert.That(repeat.DelaySeconds, Is.EqualTo(0.75f));
            Assert.That(repeat.IntervalSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void RepeatsAfterTheDelayThenEveryInterval()
        {
            var repeat = new HeldRepeat(0.5f, 0.25f);

            Assert.That(repeat.Step(1f, 0f, 0f), Is.True, "the first tilt steps at once");
            Assert.That(repeat.StepX, Is.EqualTo(1));
            Assert.That(repeat.StepY, Is.EqualTo(0));
            Assert.That(repeat.Step(1f, 0f, 0.25f), Is.False, "0.25 s held");
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.False, "0.375 s held");
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.True, "0.5 s held: the delay has passed");
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.False, "0.625 s held");
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.True, "0.75 s held: one interval later");
            Assert.That(repeat.Step(1f, 0f, 0.25f), Is.True, "1 s held: another interval later");
        }

        [Test]
        public void TheDefaultTimingStepsAtTheDefaultDelayAndInterval()
        {
            const float frame = 0.001f;
            var repeat = new HeldRepeat();
            Assert.That(repeat.Step(0f, 1f, frame), Is.True);

            var elapsed = 0.0;
            var steps = new List<double>();
            while (steps.Count < 3 && elapsed < 10.0)
            {
                elapsed += frame;
                if (repeat.Step(0f, 1f, frame))
                {
                    steps.Add(elapsed);
                }
            }

            Assert.That(steps, Has.Count.EqualTo(3));
            Assert.That(steps[0], Is.EqualTo(HeldRepeat.DefaultDelaySeconds).Within(frame * 1.5));
            Assert.That(steps[1] - steps[0], Is.EqualTo(HeldRepeat.DefaultIntervalSeconds).Within(frame * 1.5));
            Assert.That(steps[2] - steps[1], Is.EqualTo(HeldRepeat.DefaultIntervalSeconds).Within(frame * 1.5));
        }

        [Test]
        public void ALongerDelayPushesTheFirstRepeatBack()
        {
            var shortDelay = new HeldRepeat(0.25f, 0.125f);
            var longDelay = new HeldRepeat(0.5f, 0.125f);
            shortDelay.Step(1f, 0f, 0f);
            longDelay.Step(1f, 0f, 0f);

            Assert.That(shortDelay.Step(1f, 0f, 0.25f), Is.True);
            Assert.That(longDelay.Step(1f, 0f, 0.25f), Is.False);
            Assert.That(longDelay.Step(1f, 0f, 0.25f), Is.True);
        }

        [Test]
        public void ALongFrameStepsOnlyOnceAndDropsTheBacklog()
        {
            var repeat = new HeldRepeat(0.5f, 0.25f);
            repeat.Step(1f, 0f, 0f);

            Assert.That(repeat.Step(1f, 0f, 2f), Is.True, "a 2 s frame steps once, not five times");
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.False, "the skipped repeats are not paid back");
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.True, "one interval after the long frame");
        }

        [Test]
        public void ReleasingOrTurningStartsAgain()
        {
            var repeat = new HeldRepeat(0.5f, 0.25f);
            repeat.Step(1f, 0f, 0f);
            repeat.Step(1f, 0f, 0.25f);

            Assert.That(repeat.Step(0f, 1f, 0f), Is.True, "a new direction steps at once");
            Assert.That(repeat.StepX, Is.EqualTo(0));
            Assert.That(repeat.StepY, Is.EqualTo(1));
            Assert.That(repeat.Step(0f, 1f, 0.25f), Is.False, "and waits the whole delay again");

            Assert.That(repeat.Step(0f, 0f, 0.25f), Is.False);
            Assert.That(repeat.IsHeld, Is.False);
            Assert.That(repeat.StepX, Is.EqualTo(0));
            Assert.That(repeat.StepY, Is.EqualTo(0));
            Assert.That(repeat.Step(0f, 1f, 0f), Is.True, "tilting again after letting go steps at once");
        }

        [Test]
        public void ResetForgetsTheHeldDirection()
        {
            var repeat = new HeldRepeat(0.75f, 0.5f);
            repeat.Step(-1f, 0f, 0f);
            repeat.Step(-1f, 0f, 0.5f);

            repeat.Reset();

            Assert.That(repeat.IsHeld, Is.False);
            Assert.That(repeat.Step(-1f, 0f, 0f), Is.True, "the same tilt after Reset steps at once");
            Assert.That(repeat.Step(-1f, 0f, 0.5f), Is.False, "and waits the whole delay again");
        }

        [TestCase(1f, 0f, 1, 0)]
        [TestCase(-1f, 0f, -1, 0)]
        [TestCase(0f, 1f, 0, 1)]
        [TestCase(0f, -1f, 0, -1)]
        [TestCase(0.9f, 0.3f, 1, 0)]
        [TestCase(-0.2f, 0.8f, 0, 1)]
        [TestCase(0.3f, -0.95f, 0, -1)]
        [TestCase(-0.7071f, 0.7071f, -1, 0)]
        [TestCase(0f, 0f, 0, 0)]
        [TestCase(float.NaN, 1f, 0, 0)]
        [TestCase(1f, float.NaN, 0, 0)]
        public void ADiagonalSnapsToTheStrongerAxis(float tiltX, float tiltY, int x, int y)
        {
            HeldRepeat.Snap(tiltX, tiltY, out var snappedX, out var snappedY);

            Assert.That(snappedX, Is.EqualTo(x));
            Assert.That(snappedY, Is.EqualTo(y));
        }

        [Test]
        public void NoTiltStepsNothing()
        {
            var repeat = new HeldRepeat();

            Assert.That(repeat.Step(0f, 0f, 1f), Is.False);
            Assert.That(repeat.Step(float.NaN, 0f, 1f), Is.False);
            Assert.That(repeat.IsHeld, Is.False);
        }

        [Test]
        public void ZeroDelayRepeatsFromTheNextFrame()
        {
            var repeat = new HeldRepeat(0f, 0.25f);

            Assert.That(repeat.Step(1f, 0f, 0f), Is.True);
            Assert.That(repeat.Step(1f, 0f, 0f), Is.True);
            Assert.That(repeat.Step(1f, 0f, 0.125f), Is.False);
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ABadFrameTimeIsRefused(float deltaSeconds)
        {
            var repeat = new HeldRepeat();

            Assert.Throws<ArgumentOutOfRangeException>(() => repeat.Step(1f, 0f, deltaSeconds));
        }

        [Test]
        public void ABadTimingIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeldRepeat(-0.1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeldRepeat(float.NaN, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeldRepeat(0.1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeldRepeat(0.1f, float.PositiveInfinity));
        }
    }
}

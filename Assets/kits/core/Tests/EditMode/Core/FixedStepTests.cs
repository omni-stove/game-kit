using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class FixedStepTests
    {
        [Test]
        public void AFrameAsLongAsOneStepRunsOneStep()
        {
            var clock = new FixedStep(60, 5);

            Assert.That(clock.Advance(1.0 / 60.0), Is.EqualTo(1));
            Assert.That(clock.Advance(1.0 / 60.0), Is.EqualTo(1));
            Assert.That(clock.Advance(0.0), Is.Zero);
        }

        [Test]
        public void ShortFramesAddUpToAStep()
        {
            var clock = new FixedStep(60, 5);

            Assert.That(clock.Advance(1.0 / 120.0), Is.Zero);
            Assert.That(clock.Advance(1.0 / 120.0), Is.EqualTo(1));
        }

        [Test]
        public void TheRestOfAFrameIsCarriedToTheNext()
        {
            var clock = new FixedStep(10, 8);

            Assert.That(clock.Advance(0.15), Is.EqualTo(1));
            Assert.That(clock.Advance(0.05), Is.EqualTo(1), "the 0.05 carried from the first frame makes a whole step");
            Assert.That(clock.Advance(0.05), Is.Zero);
        }

        [Test]
        public void ALongFrameRunsSeveralSteps()
        {
            var clock = new FixedStep(60, 5);

            Assert.That(clock.Advance(3.0 / 60.0), Is.EqualTo(3));
        }

        [Test]
        public void AFrameLongerThanTheLimitRunsOnlyTheLimitAndDropsTheRest()
        {
            var clock = new FixedStep(60, 3);

            Assert.That(clock.Advance(1.0), Is.EqualTo(3));
            Assert.That(clock.Advance(0.0), Is.Zero, "what was over the limit is not carried");
            Assert.That(clock.Advance(1.0 / 60.0), Is.EqualTo(1));
        }

        [Test]
        public void ResetDropsTheCarriedTime()
        {
            var clock = new FixedStep(60, 5);
            clock.Advance(1.0 / 120.0);

            clock.Reset();

            Assert.That(clock.Advance(1.0 / 120.0), Is.Zero);
        }

        [Test]
        public void TheRateAndTheLimitAreKept()
        {
            var clock = new FixedStep(30, 2);

            Assert.That(clock.StepsPerSecond, Is.EqualTo(30));
            Assert.That(clock.MaxStepsPerFrame, Is.EqualTo(2));
            Assert.That(clock.StepSeconds, Is.EqualTo(1.0 / 30.0));
            Assert.That(clock.Advance(1.0), Is.EqualTo(2));
        }

        [TestCase(0, 1)]
        [TestCase(60, 0)]
        [TestCase(-1, 5)]
        public void ARateOrALimitBelowOneIsRefused(int stepsPerSecond, int maxStepsPerFrame)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedStep(stepsPerSecond, maxStepsPerFrame));
        }

        [TestCase(-0.01)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void TimeThatIsNotANonNegativeFiniteNumberIsRefused(double seconds)
        {
            var clock = new FixedStep(60, 5);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
        }

        [TestCase(1.0, 60, 60)]
        [TestCase(0.5, 10, 5)]
        [TestCase(0.51, 10, 6)]
        [TestCase(0.01, 10, 1)]
        public void TicksForRoundsTheSecondsUpToWholeTicks(double seconds, int stepsPerSecond, int expected)
        {
            Assert.That(FixedStep.TicksFor(seconds, stepsPerSecond), Is.EqualTo(expected));
        }

        [Test]
        public void TicksForDoesNotAddATickForTheRoundingOfAFloat()
        {
            Assert.That(FixedStep.TicksFor(0.1f, 30), Is.EqualTo(3), "0.1f times 30 is a little over 3");
            Assert.That(FixedStep.TicksFor(0.7f, 10), Is.EqualTo(7));
        }

        [Test]
        public void TicksForWaitsAtLeastOneTick()
        {
            Assert.That(FixedStep.TicksFor(0.0, 60), Is.EqualTo(1));
        }

        [Test]
        public void TicksForStopsAtTheLargestCount()
        {
            Assert.That(FixedStep.TicksFor(1e12, 60), Is.EqualTo(int.MaxValue));
        }

        [TestCase(-0.01, 60)]
        [TestCase(double.NaN, 60)]
        [TestCase(double.PositiveInfinity, 60)]
        [TestCase(1.0, 0)]
        public void TicksForRefusesTimeOrARateItCannotCount(double seconds, int stepsPerSecond)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FixedStep.TicksFor(seconds, stepsPerSecond));
        }
    }
}

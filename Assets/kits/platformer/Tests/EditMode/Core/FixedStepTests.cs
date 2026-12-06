using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class FixedStepTests
    {
        [Test]
        public void AFrameAsLongAsOneStepRunsOneStep()
        {
            var clock = new FixedStep(60, 5);

            Assert.That(clock.Advance(1.0 / 60.0), Is.EqualTo(1));
            Assert.That(clock.Advance(1.0 / 60.0), Is.EqualTo(1));
        }

        [Test]
        public void ShortFramesAddUpToAStep()
        {
            var clock = new FixedStep(60, 5);

            Assert.That(clock.Advance(1.0 / 120.0), Is.Zero);
            Assert.That(clock.Advance(1.0 / 120.0), Is.EqualTo(1));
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
            var clock = new FixedStep(60, 5);

            Assert.That(clock.Advance(1.0), Is.EqualTo(5));
            Assert.That(clock.Advance(0.0), Is.Zero, "what was over the limit is not carried");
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
        public void TheSpecGivesTheRateAndTheLimit()
        {
            var clock = new FixedStep(new Spec(stepsPerSecond: 30, maxStepsPerFrame: 2));

            Assert.That(clock.StepSeconds, Is.EqualTo(1.0 / 30.0));
            Assert.That(clock.Advance(1.0), Is.EqualTo(2));
        }

        [TestCase(-0.01)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void TimeThatIsNotANonNegativeFiniteNumberIsRefused(double seconds)
        {
            var clock = new FixedStep(60, 5);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
        }
    }
}

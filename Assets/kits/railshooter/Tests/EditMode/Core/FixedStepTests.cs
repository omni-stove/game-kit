using System;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class FixedStepTests
    {
        [Test]
        public void AFrameOfOneStepGivesOneStep()
        {
            var step = new FixedStep(60, 8);

            Assert.That(step.Advance(1.0 / 60.0), Is.EqualTo(1));
            Assert.That(step.StepSeconds, Is.EqualTo(1f / 60f));
        }

        [Test]
        public void TheRestOfAFrameIsCarriedToTheNext()
        {
            var step = new FixedStep(10, 8);

            Assert.That(step.Advance(0.15), Is.EqualTo(1));
            Assert.That(step.Advance(0.05), Is.EqualTo(1), "the 0.05 carried from the first frame makes a whole step");
            Assert.That(step.Advance(0.05), Is.EqualTo(0));
        }

        [Test]
        public void ALongFrameIsCutAtTheLimitAndNothingIsCarried()
        {
            var step = new FixedStep(60, 4);

            Assert.That(step.Advance(1.0), Is.EqualTo(4));
            Assert.That(step.Advance(0.0), Is.EqualTo(0));
        }

        [Test]
        public void ResetDropsTheCarriedTime()
        {
            var step = new FixedStep(10, 8);
            step.Advance(0.09);

            step.Reset();

            Assert.That(step.Advance(0.05), Is.EqualTo(0));
        }

        [Test]
        public void TheViewSetsTheRateAndTheLimit()
        {
            var step = new FixedStep(new ViewSpec(stepsPerSecond: 30, maxStepsPerFrame: 2));

            Assert.That(step.StepsPerSecond, Is.EqualTo(30));
            Assert.That(step.MaxStepsPerFrame, Is.EqualTo(2));
        }

        [Test]
        public void RefusesWhatCannotBeStepped()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedStep(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedStep(60, 0));
            Assert.Throws<ArgumentNullException>(() => new FixedStep(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedStep(60, 8).Advance(-0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedStep(60, 8).Advance(double.NaN));
        }
    }
}

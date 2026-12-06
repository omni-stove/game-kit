using System;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class FixedStepTests
    {
        [Test]
        public void ASixtiethOfASecondIsOneStepAtSixtyPerSecond()
        {
            var step = new FixedStep(60, 5);

            Assert.That(step.Advance(1.0 / 60.0), Is.EqualTo(1));
            Assert.That(step.Advance(0.0), Is.EqualTo(0));
        }

        [Test]
        public void TheRemainderIsCarriedToTheNextFrame()
        {
            var step = new FixedStep(60, 5);

            Assert.That(step.Advance(1.0 / 120.0), Is.EqualTo(0));
            Assert.That(step.Advance(1.0 / 120.0), Is.EqualTo(1));
        }

        [Test]
        public void ALongFrameIsCappedAndTheRestIsDropped()
        {
            var step = new FixedStep(new Spec(stepsPerSecond: 60, maxStepsPerFrame: 3));

            Assert.That(step.Advance(1.0), Is.EqualTo(3));
            Assert.That(step.Advance(1.0 / 60.0), Is.EqualTo(1));
        }

        [Test]
        public void ResetDropsTheRemainder()
        {
            var step = new FixedStep(60, 5);
            step.Advance(1.0 / 120.0);

            step.Reset();

            Assert.That(step.Advance(1.0 / 120.0), Is.EqualTo(0));
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ATimeThatIsNotAFiniteNonNegativeNumberIsRefused(double seconds)
        {
            var step = new FixedStep(60, 5);

            Assert.Throws<ArgumentOutOfRangeException>(() => step.Advance(seconds));
        }
    }
}

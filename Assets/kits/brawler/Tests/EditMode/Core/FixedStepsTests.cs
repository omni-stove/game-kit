using System;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class FixedStepsTests
    {
        private const float _step = 1f / 60f;

        [Test]
        public void AFrameAsLongAsAStepTakesOneStep()
        {
            var steps = new FixedSteps(_step);

            for (var i = 0; i < 120; i++)
            {
                Assert.That(steps.Take(_step), Is.EqualTo(1), "frame " + i);
            }
        }

        [Test]
        public void ShortFramesAddUpToAStep()
        {
            var steps = new FixedSteps(_step);

            Assert.That(steps.Take(_step / 2f), Is.Zero);
            Assert.That(steps.Pending, Is.EqualTo(_step / 2f).Within(1e-6f));
            Assert.That(steps.Take(_step / 2f), Is.EqualTo(1));
            Assert.That(steps.Take(_step * 2.5f), Is.EqualTo(2));
        }

        [Test]
        public void ALongFrameIsCappedAndItsRestDropped()
        {
            var steps = new FixedSteps(_step, 3);

            Assert.That(steps.Take(1f), Is.EqualTo(3));
            Assert.That(steps.Pending, Is.Zero, "the rest is dropped so heavy frames do not pile up");
            Assert.That(steps.Take(float.PositiveInfinity), Is.EqualTo(3));
        }

        [Test]
        public void NoTimeOrABrokenTimeTakesNoStep()
        {
            var steps = new FixedSteps(_step);

            Assert.That(steps.Take(0f), Is.Zero);
            Assert.That(steps.Take(-1f), Is.Zero);
            Assert.That(steps.Take(float.NaN), Is.Zero);
            Assert.That(steps.Pending, Is.Zero);
        }

        [Test]
        public void ResetForgetsTheTimeCarriedOver()
        {
            var steps = new FixedSteps(_step);
            steps.Take(_step / 2f);

            steps.Reset();

            Assert.That(steps.Pending, Is.Zero);
        }

        [Test]
        public void RefusesAStepOrCapThatCannotWork()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedSteps(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedSteps(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedSteps(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedSteps(_step, 0));
        }
    }
}

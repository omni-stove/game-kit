using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChainIkSpecTests
    {
        [Test]
        public void TheDefaultHoldsTheDefaultValues()
        {
            var spec = ChainIkSpec.Default;

            Assert.That(spec.Iterations, Is.EqualTo(10));
            Assert.That(spec.Tolerance, Is.EqualTo(0.001f));
            Assert.That(spec.PoleWeight, Is.EqualTo(1f));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(8f));
        }

        [Test]
        public void TheDefaultConstantsPassTheChecks()
        {
            var spec = new ChainIkSpec(
                ChainIkSpec.DefaultIterations,
                ChainIkSpec.DefaultTolerance,
                ChainIkSpec.DefaultPoleWeight,
                ChainIkSpec.DefaultWeightBlendSpeed);

            Assert.That(spec.Iterations, Is.EqualTo(ChainIkSpec.DefaultIterations));
            Assert.That(spec.Tolerance, Is.EqualTo(ChainIkSpec.DefaultTolerance));
            Assert.That(spec.PoleWeight, Is.EqualTo(ChainIkSpec.DefaultPoleWeight));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(ChainIkSpec.DefaultWeightBlendSpeed));
        }

        [Test]
        public void TheWeightMovesTowardTheGoalAtTheBlendSpeed()
        {
            var spec = new ChainIkSpec(weightBlendSpeed: 4f);

            Assert.That(spec.StepWeight(0f, 1f, 0.1f), Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(spec.StepWeight(1f, 0f, 0.1f), Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(spec.StepWeight(0.9f, 1f, 0.1f), Is.EqualTo(1f), "the step stops at the goal");
            Assert.That(spec.StepWeight(0.1f, 0f, 0.1f), Is.EqualTo(0f), "the step stops at the goal");
            Assert.That(spec.StepWeight(0.5f, 1f, 0f), Is.EqualTo(0.5f));
        }

        [Test]
        public void StepWeightRejectsInvalidValues()
        {
            var spec = ChainIkSpec.Default;

            Assert.Throws<ArgumentOutOfRangeException>(() => spec.StepWeight(-0.1f, 1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.StepWeight(0f, 1.1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.StepWeight(0f, 1f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.StepWeight(0f, 1f, float.NaN));
        }

        [Test]
        public void TheEdgesOfTheRangesAreAllowed()
        {
            var spec = new ChainIkSpec(iterations: 1, poleWeight: 0f);

            Assert.That(spec.Iterations, Is.EqualTo(1));
            Assert.That(spec.PoleWeight, Is.Zero);
        }

        [Test]
        public void OutOfRangeValuesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(iterations: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(iterations: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(tolerance: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(tolerance: -0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(tolerance: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(tolerance: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(poleWeight: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(poleWeight: 1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(poleWeight: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(weightBlendSpeed: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(weightBlendSpeed: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainIkSpec(weightBlendSpeed: float.PositiveInfinity));
        }
    }
}

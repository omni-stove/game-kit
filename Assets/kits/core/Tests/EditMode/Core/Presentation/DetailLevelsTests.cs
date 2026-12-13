using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DetailLevelsTests
    {
        // 段の境目は 10 と 20、30 より遠いと描かない。境目を 1 越えるまで段を変えない。
        private static readonly float[] _oneLevel = { 10f };
        private static readonly DetailSpec _spec = new DetailSpec(new[] { 10f, 20f }, cullDistance: 30f, hysteresis: 1f);

        [Test]
        public void WithoutAPreviousStepTheDistanceAloneDecides()
        {
            Assert.That(Next(0f, DetailStep.Unknown), Is.EqualTo(new DetailStep(0, true)));
            Assert.That(Next(9.99f, DetailStep.Unknown), Is.EqualTo(new DetailStep(0, true)));
            Assert.That(Next(10f, DetailStep.Unknown), Is.EqualTo(new DetailStep(1, true)), "the boundary belongs to the far side");
            Assert.That(Next(19.99f, DetailStep.Unknown), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(Next(20f, DetailStep.Unknown), Is.EqualTo(new DetailStep(2, true)));
            Assert.That(Next(29.99f, DetailStep.Unknown), Is.EqualTo(new DetailStep(2, true)));
            Assert.That(Next(30f, DetailStep.Unknown), Is.EqualTo(new DetailStep(2, false)), "hidden keeps the coarsest level");
            Assert.That(Next(float.PositiveInfinity, DetailStep.Unknown), Is.EqualTo(new DetailStep(2, false)));
        }

        [Test]
        public void GoingFarTheLevelChangesOnlyOneHysteresisPastTheBoundary()
        {
            var near = new DetailStep(0, true);

            Assert.That(Next(10f, near), Is.EqualTo(near));
            Assert.That(Next(10.99f, near), Is.EqualTo(near));
            Assert.That(Next(11f, near), Is.EqualTo(new DetailStep(1, true)), "10 + 1");
        }

        [Test]
        public void ComingNearTheLevelChangesOnlyOneHysteresisInsideTheBoundary()
        {
            var middle = new DetailStep(1, true);

            Assert.That(Next(9.5f, middle), Is.EqualTo(middle));
            Assert.That(Next(9f, middle), Is.EqualTo(middle), "exactly 10 - 1 is still inside the band");
            Assert.That(Next(8.99f, middle), Is.EqualTo(new DetailStep(0, true)));
        }

        [Test]
        public void MovingBackAndForthAcrossABoundaryInsideTheBandNeverFlickers()
        {
            var step = Next(9.5f, DetailStep.Unknown);
            var seen = step;
            foreach (var distance in new[] { 10.2f, 9.8f, 10.9f, 9.1f, 10.5f, 9.6f, 10.99f, 9f })
            {
                step = Next(distance, step);
                Assert.That(step, Is.EqualTo(seen), "distance " + distance);
            }

            step = Next(11f, step);
            Assert.That(step, Is.EqualTo(new DetailStep(1, true)));
            foreach (var distance in new[] { 10.5f, 9.1f, 10.9f, 9f, 11.5f })
            {
                step = Next(distance, step);
                Assert.That(step, Is.EqualTo(new DetailStep(1, true)), "distance " + distance);
            }
        }

        [Test]
        public void TheCullDistanceHidesAndUsesTheSameBand()
        {
            var far = new DetailStep(2, true);
            var hidden = new DetailStep(2, false);

            Assert.That(Next(30.5f, far), Is.EqualTo(far));
            Assert.That(Next(31f, far), Is.EqualTo(hidden), "30 + 1");
            Assert.That(Next(29.5f, hidden), Is.EqualTo(hidden));
            Assert.That(Next(29f, hidden), Is.EqualTo(hidden), "exactly 30 - 1 stays hidden");
            Assert.That(Next(28.99f, hidden), Is.EqualTo(far));
        }

        [Test]
        public void AJumpCrossesEveryBoundaryAtOnce()
        {
            Assert.That(Next(100f, new DetailStep(0, true)), Is.EqualTo(new DetailStep(2, false)));
            Assert.That(Next(0f, new DetailStep(2, false)), Is.EqualTo(new DetailStep(0, true)));
            Assert.That(Next(15f, new DetailStep(2, false)), Is.EqualTo(new DetailStep(1, true)));
        }

        [Test]
        public void WithoutACullDistanceNothingIsEverHidden()
        {
            var spec = new DetailSpec(_oneLevel);

            Assert.That(DetailLevels.Next(spec, 1e6f, DetailStep.Unknown), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(DetailLevels.Next(spec, float.PositiveInfinity, new DetailStep(0, true)), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(DetailLevels.Next(DetailSpec.Default, 1e6f, DetailStep.Unknown), Is.EqualTo(new DetailStep(0, true)));
        }

        [Test]
        public void WithOneLevelOnlyTheCullDistanceCounts()
        {
            var spec = new DetailSpec(cullDistance: 50f, hysteresis: 2f);

            Assert.That(DetailLevels.Next(spec, 49f, DetailStep.Unknown), Is.EqualTo(new DetailStep(0, true)));
            Assert.That(DetailLevels.Next(spec, 51f, new DetailStep(0, true)), Is.EqualTo(new DetailStep(0, true)));
            Assert.That(DetailLevels.Next(spec, 52f, new DetailStep(0, true)), Is.EqualTo(new DetailStep(0, false)));
            Assert.That(DetailLevels.Next(spec, 48f, new DetailStep(0, false)), Is.EqualTo(new DetailStep(0, false)));
            Assert.That(DetailLevels.Next(spec, 47.9f, new DetailStep(0, false)), Is.EqualTo(new DetailStep(0, true)));
        }

        [Test]
        public void AStepFromOtherDataIsPulledIntoRange()
        {
            var spec = new DetailSpec(_oneLevel);

            Assert.That(DetailLevels.Next(spec, 15f, new DetailStep(5, true)), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(DetailLevels.Next(spec, 15f, new DetailStep(1, false)), Is.EqualTo(new DetailStep(1, true)), "the data no longer hides");
        }

        [Test]
        public void ANaNDistanceKeepsThePreviousStepAndANegativeOneCountsAsZero()
        {
            Assert.That(Next(float.NaN, new DetailStep(1, true)), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(Next(float.NaN, new DetailStep(2, false)), Is.EqualTo(new DetailStep(2, false)));
            Assert.That(Next(float.NaN, DetailStep.Unknown), Is.EqualTo(new DetailStep(0, true)));
            Assert.That(Next(-5f, new DetailStep(2, false)), Is.EqualTo(new DetailStep(0, true)));
        }

        [Test]
        public void TheUnknownStepIsNotAShownStep()
        {
            Assert.That(DetailStep.Unknown.Known, Is.False);
            Assert.That(new DetailStep(0, true).Known, Is.True);
            Assert.That(DetailStep.Unknown, Is.Not.EqualTo(new DetailStep(0, false)));
            Assert.That(new DetailStep(1, true) == new DetailStep(1, true), Is.True);
            Assert.That(new DetailStep(1, true) != new DetailStep(1, false), Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailStep(-1, true));
            Assert.Throws<ArgumentNullException>(() => DetailLevels.Next(null, 1f, DetailStep.Unknown));
        }

        private static DetailStep Next(float distance, DetailStep previous)
        {
            return DetailLevels.Next(_spec, distance, previous);
        }
    }
}

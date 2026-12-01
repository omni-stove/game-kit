using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FootPlacementSpecTests
    {
        [Test]
        public void TheDefaultHoldsTheDefaultValues()
        {
            var spec = FootPlacementSpec.Default;

            Assert.That(spec.HeightFollowSpeed, Is.EqualTo(12f));
            Assert.That(spec.SnapHeightDifference, Is.EqualTo(1f));
            Assert.That(spec.RaycastUp, Is.EqualTo(0.5f));
            Assert.That(spec.RaycastDown, Is.EqualTo(0.5f));
            Assert.That(spec.FootHeight, Is.EqualTo(0.08f));
            Assert.That(spec.MaxPelvisDrop, Is.EqualTo(0.4f));
            Assert.That(spec.MaxFootTiltDegrees, Is.EqualTo(30f));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(8f));
            Assert.That(spec.IkCullDistance, Is.EqualTo(25f));
            Assert.That(spec.RaycastLength, Is.EqualTo(1f));
        }

        [Test]
        public void ZeroIsAllowedWhereItTurnsTheFeatureOff()
        {
            var spec = new FootPlacementSpec(raycastUp: 0f, footHeight: 0f, maxPelvisDrop: 0f, maxFootTiltDegrees: 0f);

            Assert.That(spec.RaycastUp, Is.Zero);
            Assert.That(spec.FootHeight, Is.Zero);
            Assert.That(spec.MaxPelvisDrop, Is.Zero);
            Assert.That(spec.MaxFootTiltDegrees, Is.Zero);
        }

        [Test]
        public void OutOfRangeValuesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(heightFollowSpeed: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(heightFollowSpeed: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(snapHeightDifference: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(raycastUp: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(raycastDown: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(footHeight: -0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(maxPelvisDrop: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(maxFootTiltDegrees: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(maxFootTiltDegrees: 90f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(weightBlendSpeed: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootPlacementSpec(ikCullDistance: -5f));
        }

        [Test]
        public void IkIsSolvedUpToTheCullDistance()
        {
            var spec = new FootPlacementSpec(ikCullDistance: 20f);

            Assert.That(spec.SolvesAt(0f), Is.True);
            Assert.That(spec.SolvesAt(20f), Is.True);
            Assert.That(spec.SolvesAt(20.5f), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.SolvesAt(-1f));
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class StridePoseTests
    {
        private static readonly StrideSpec _spec = StrideSpec.Default;

        [Test]
        public void TheDefaultsAreTheMeasuredClipSpeeds()
        {
            Assert.That(_spec.WalkClipSpeed, Is.EqualTo(1.37f));
            Assert.That(_spec.RunClipSpeed, Is.EqualTo(2.94f));
            Assert.That(_spec.FastRunClipSpeed, Is.EqualTo(5.55f));
            Assert.That(_spec.WalkStartSpeed, Is.EqualTo(0.4f));
            Assert.That(_spec.FastRunStartSpeed, Is.EqualTo(4f));
            Assert.That(_spec.MinRate, Is.EqualTo(0.5f));
            Assert.That(_spec.MaxRate, Is.EqualTo(1.5f));
            Assert.That(_spec.BackwardDegrees, Is.EqualTo(100f));
            Assert.That(_spec.ForwardDegrees, Is.EqualTo(80f));
        }

        [Test]
        public void ClipSpeedsMustRiseFromWalkToFastRun()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(walkClipSpeed: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(runClipSpeed: 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(fastRunClipSpeed: 2.94f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(fastRunStartSpeed: 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(minRate: 2f, maxRate: 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(forwardDegrees: 120f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideSpec(backwardDegrees: 181f));
            Assert.Throws<ArgumentNullException>(() => StridePose.For(null, 0f, 1f, false));
        }

        [TestCase(0f, 0f)]
        [TestCase(StrideSpec.DefaultWalkClipSpeed, 1f)]
        [TestCase(StrideSpec.DefaultRunClipSpeed, 2f)]
        [TestCase(StrideSpec.DefaultFastRunStartSpeed, 3f)]
        [TestCase(8f, 3f)]
        public void BlendsToTheClipThatMovesAtTheSpeed(float speed, float blend)
        {
            Assert.That(StridePose.For(_spec, 0f, speed, false).Blend, Is.EqualTo(blend).Within(1e-4f));
        }

        [TestCase(0f, 1f)]
        [TestCase(0.1f, StrideSpec.DefaultMinRate)]
        [TestCase(1f, 1f / StrideSpec.DefaultWalkClipSpeed)]
        [TestCase(2f, 1f)]
        [TestCase(5f, 5f / StrideSpec.DefaultFastRunClipSpeed)]
        [TestCase(20f, StrideSpec.DefaultMaxRate)]
        public void PlaysAtTheRateThatCoversTheSpeed(float speed, float rate)
        {
            Assert.That(StridePose.For(_spec, 0f, speed, false).Rate, Is.EqualTo(rate).Within(1e-4f));
        }

        [Test]
        public void TheConfiguredClipSpeedsSetTheRate()
        {
            var spec = new StrideSpec(walkClipSpeed: 1f, runClipSpeed: 2f, fastRunClipSpeed: 3f, fastRunStartSpeed: 2.5f);

            Assert.That(StridePose.For(spec, 0f, 1f, false).Blend, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(StridePose.For(spec, 0f, 1f, false).Rate, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(StridePose.For(spec, 0f, 1.2f, false).Rate, Is.EqualTo(1f).Within(1e-4f));
        }

        [TestCase(1f, 0f, 90f)]
        [TestCase(-1f, 0f, -90f)]
        [TestCase(1f, 1f, 45f)]
        [TestCase(1f, -1f, -45f)]
        [TestCase(-1f, -1f, 45f)]
        [TestCase(0f, -1f, 0f)]
        public void TurnsLegsAlongTheMovement(float right, float forward, float degrees)
        {
            Assert.That(StridePose.For(_spec, right, forward, false).LegDegrees, Is.EqualTo(degrees).Within(1e-3f));
        }

        [Test]
        public void PlaysInReverseWhenMovingBackward()
        {
            Assert.That(StridePose.For(_spec, 0f, -2f, false).Rate, Is.EqualTo(-1f).Within(1e-4f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KeepsItsDirectionWhenMovingSideways(bool backward)
        {
            Assert.That(StridePose.For(_spec, 1f, 0f, backward).Backward, Is.EqualTo(backward));
        }

        [Test]
        public void AVelocityThatIsNotANumberStandsStill()
        {
            var pose = StridePose.For(_spec, float.NaN, 1f, true);

            Assert.That(pose.Blend, Is.EqualTo(0f));
            Assert.That(pose.Rate, Is.EqualTo(1f));
            Assert.That(pose.LegDegrees, Is.EqualTo(0f));
            Assert.That(pose.Backward, Is.True);
        }
    }
}

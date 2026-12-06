using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class GroundSnapTests
    {
        private const float _reach = 0.3f;
        private const float _slopeLimit = 45f;

        [Test]
        public void ProbesWhenTheBodyLeftTheGroundWhileNotRising()
        {
            Assert.That(GroundSnap.ShouldProbe(true, false, PlayerMotor.GroundedVerticalSpeed, _reach), Is.True);
            Assert.That(GroundSnap.ShouldProbe(true, false, 0f, _reach), Is.True);
        }

        [Test]
        public void DoesNotProbeWhileStillGrounded()
        {
            Assert.That(GroundSnap.ShouldProbe(true, true, PlayerMotor.GroundedVerticalSpeed, _reach), Is.False);
        }

        [Test]
        public void DoesNotProbeWhenTheTickStartedInTheAir()
        {
            Assert.That(GroundSnap.ShouldProbe(false, false, -5f, _reach), Is.False);
        }

        [Test]
        public void DoesNotProbeWhileRising()
        {
            Assert.That(GroundSnap.ShouldProbe(true, false, 6.9f, _reach), Is.False);
        }

        [Test]
        public void DoesNotProbeWithoutReach()
        {
            Assert.That(GroundSnap.ShouldProbe(true, false, PlayerMotor.GroundedVerticalSpeed, 0f), Is.False);
        }

        [Test]
        public void ProbeRejectsNaN()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundSnap.ShouldProbe(true, false, float.NaN, _reach));
        }

        [Test]
        public void AFlatFloorWithinReachIsFooting()
        {
            Assert.That(GroundSnap.IsFooting(0.2f, _reach, 1f, _slopeLimit), Is.True);
            Assert.That(GroundSnap.IsFooting(_reach, _reach, 1f, _slopeLimit), Is.True);
        }

        [Test]
        public void AFloorBeyondReachIsNotFooting()
        {
            Assert.That(GroundSnap.IsFooting(0.31f, _reach, 1f, _slopeLimit), Is.False);
        }

        [Test]
        public void ASlopeUpToTheLimitIsFooting()
        {
            var at30 = (float)Math.Cos(30.0 * Math.PI / 180.0);
            Assert.That(GroundSnap.IsFooting(0.1f, _reach, at30, _slopeLimit), Is.True);
        }

        [Test]
        public void ASlopeSteeperThanTheLimitIsNotFooting()
        {
            var at60 = (float)Math.Cos(60.0 * Math.PI / 180.0);
            Assert.That(GroundSnap.IsFooting(0.1f, _reach, at60, _slopeLimit), Is.False);
        }

        [Test]
        public void AWallOrCeilingIsNotFooting()
        {
            Assert.That(GroundSnap.IsFooting(0.1f, _reach, 0f, 90f), Is.False);
            Assert.That(GroundSnap.IsFooting(0.1f, _reach, -1f, 180f), Is.False);
        }

        [Test]
        public void ANegativeDistanceIsNotFooting()
        {
            Assert.That(GroundSnap.IsFooting(-0.01f, _reach, 1f, _slopeLimit), Is.False);
        }

        [Test]
        public void FloorBelowLengthOnAFlatLimitIsTheRadiusPlusTheReach()
        {
            Assert.That(GroundSnap.MaxFloorBelowLength(0.5f, _reach, 0f), Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void FloorBelowLengthAddsTheDepthOfAWalkableSlope()
        {
            // 0.5 / cos(45°) + 0.3
            Assert.That(GroundSnap.MaxFloorBelowLength(0.5f, _reach, _slopeLimit), Is.EqualTo(1.0071068f).Within(1e-5f));
        }

        [Test]
        public void FloorBelowLengthOnAFlatFloorIsTheRadiusPlusTheReach()
        {
            Assert.That(GroundSnap.FloorBelowLength(0.5f, _reach, 1f, _slopeLimit), Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void FloorBelowLengthFollowsTheFloorNormal()
        {
            // 0.5 / cos(45°) + 0.3
            Assert.That(
                GroundSnap.FloorBelowLength(0.5f, _reach, (float)Math.Cos(Math.PI / 4.0), _slopeLimit),
                Is.EqualTo(1.0071068f).Within(1e-4f));
        }

        [Test]
        public void FloorBelowLengthTreatsAFaceSteeperThanTheLimitAsTheLimit()
        {
            Assert.That(
                GroundSnap.FloorBelowLength(0.5f, _reach, 0.1f, _slopeLimit),
                Is.EqualTo(GroundSnap.MaxFloorBelowLength(0.5f, _reach, _slopeLimit)));
        }

        [Test]
        public void FloorBelowLengthStaysFiniteAtOrAboveNinetyDegrees()
        {
            var at89 = GroundSnap.MaxFloorBelowLength(0.5f, _reach, 89f);
            Assert.That(GroundSnap.MaxFloorBelowLength(0.5f, _reach, 90f), Is.EqualTo(at89));
            Assert.That(GroundSnap.MaxFloorBelowLength(0.5f, _reach, 180f), Is.EqualTo(at89));
            Assert.That(float.IsInfinity(at89), Is.False);
        }

        [Test]
        public void FloorBelowLengthRejectsASlopeLimitOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundSnap.MaxFloorBelowLength(0.5f, _reach, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundSnap.MaxFloorBelowLength(0.5f, _reach, 181f));
        }

        [Test]
        public void FootingRejectsASlopeLimitOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundSnap.IsFooting(0.1f, _reach, 1f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundSnap.IsFooting(0.1f, _reach, 1f, 181f));
        }
    }
}

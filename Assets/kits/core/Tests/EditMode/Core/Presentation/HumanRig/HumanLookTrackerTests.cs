using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class HumanLookTrackerTests
    {
        private static HumanLookSpec Instant => new HumanLookSpec(blendSeconds: 0f);

        [Test]
        public void TheDefaultsAreTheTunedValues()
        {
            var spec = HumanLookSpec.Default;

            Assert.That(spec.MaxYawDegrees, Is.EqualTo(70f));
            Assert.That(spec.MaxPitchUpDegrees, Is.EqualTo(40f));
            Assert.That(spec.MaxPitchDownDegrees, Is.EqualTo(35f));
            Assert.That(spec.GiveUpYawDegrees, Is.EqualTo(110f));
            Assert.That(spec.RegainMarginDegrees, Is.EqualTo(10f));
            Assert.That(spec.Sharpness, Is.EqualTo(8f));
            Assert.That(spec.BlendSeconds, Is.EqualTo(0.3f));
            Assert.That(spec.TorsoShare, Is.EqualTo(0.2f));
            Assert.That(spec.NeckShare, Is.EqualTo(0.3f));
            Assert.That(spec.MaxCameraDistance, Is.EqualTo(30f));
        }

        [Test]
        public void ValuesOutsideTheirRangeAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanLookSpec(maxYawDegrees: 91f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanLookSpec(sharpness: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanLookSpec(blendSeconds: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HumanLookSpec(torsoShare: 0.6f, neckShare: 0.6f));
            Assert.Throws<ArgumentNullException>(() => new HumanLookTracker(null));
        }

        [TestCase(100f, 80f, 70f, 40f)]
        [TestCase(-100f, -80f, -70f, -35f)]
        [TestCase(20f, 10f, 20f, 10f)]
        public void TheAnglesStopAtTheirLimits(float yaw, float pitch, float expectedYaw, float expectedPitch)
        {
            var tracker = new HumanLookTracker(Instant);

            tracker.Follow(yaw, pitch, 1f, 0.1f);

            Assert.That(tracker.YawDegrees, Is.EqualTo(expectedYaw).Within(1e-4f));
            Assert.That(tracker.PitchDegrees, Is.EqualTo(expectedPitch).Within(1e-4f));
            Assert.That(tracker.Weight, Is.EqualTo(1f));
        }

        [Test]
        public void ATargetBehindIsGivenUpUntilItComesWellBackToTheFront()
        {
            var tracker = new HumanLookTracker(Instant);
            tracker.Follow(105f, 0f, 1f, 0.1f);
            Assert.That(tracker.Weight, Is.EqualTo(0f), "it has not come within 100 degrees yet");

            tracker.Follow(99f, 0f, 1f, 0.1f);
            Assert.That(tracker.Weight, Is.EqualTo(1f));
            tracker.Follow(105f, 0f, 1f, 0.1f);
            Assert.That(tracker.Weight, Is.EqualTo(1f));
            tracker.Follow(111f, 0f, 1f, 0.1f);
            Assert.That(tracker.Weight, Is.EqualTo(0f));
        }

        [Test]
        public void TheWeightComesAndGoesOverTheBlendSeconds()
        {
            var tracker = new HumanLookTracker(new HumanLookSpec(blendSeconds: 0.4f));

            tracker.Follow(10f, 0f, 1f, 0.1f);
            Assert.That(tracker.Weight, Is.EqualTo(0.25f).Within(1e-5f));
            tracker.Follow(10f, 0f, 1f, 1f);
            Assert.That(tracker.Weight, Is.EqualTo(1f));
            tracker.Release(0.1f);
            Assert.That(tracker.Weight, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(tracker.YawDegrees, Is.EqualTo(10f).Within(1e-4f), "the angle stays while the weight fades");
        }

        [Test]
        public void AMovedTargetIsFollowedAtTheSharpness()
        {
            var tracker = new HumanLookTracker(new HumanLookSpec(sharpness: 2f, blendSeconds: 0f));
            tracker.Follow(0f, 0f, 1f, 0.1f);

            tracker.Follow(50f, 0f, 1f, 0.5f);

            Assert.That(tracker.YawDegrees, Is.EqualTo(50f * (1f - (float)Math.Exp(-1f))).Within(1e-3f));
        }

        [Test]
        public void DistanceZeroNeverCutsTheSolve()
        {
            Assert.That(HumanLookSpec.Default.SolvesAt(30f), Is.True);
            Assert.That(HumanLookSpec.Default.SolvesAt(30.1f), Is.False);
            Assert.That(new HumanLookSpec(maxCameraDistance: 0f).SolvesAt(1000f), Is.True);
        }
    }
}

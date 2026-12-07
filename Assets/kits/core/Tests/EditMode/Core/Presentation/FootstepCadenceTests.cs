using System;
using GameKit.Core.Surfaces;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FootstepCadenceTests
    {
        private const float _tolerance = 1e-5f;

        [Test]
        public void TheDefaultCadenceReadsTheDefaultSpec()
        {
            var cadence = new FootstepCadence();

            Assert.That(cadence.Spec, Is.SameAs(FootstepCadenceSpec.Default));
            Assert.That(cadence.StrideFor(false, false), Is.EqualTo(2.2f));
            Assert.That(cadence.StrideFor(false, true), Is.EqualTo(2.6f));
            Assert.That(cadence.StrideFor(true, false), Is.EqualTo(1.5f));
            Assert.That(cadence.StrideFor(true, true), Is.EqualTo(1.5f), "crouching wins over sprinting");
            Assert.That(cadence.VolumeFor(false, false), Is.EqualTo(0.6f));
            Assert.That(cadence.VolumeFor(false, true), Is.EqualTo(0.85f));
            Assert.That(cadence.VolumeFor(true, true), Is.EqualTo(0.2f));
            Assert.That(cadence.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheIntervalIsTheStrideOverTheSpeed()
        {
            var cadence = new FootstepCadence();

            Assert.That(cadence.IntervalFor(4f, false, false), Is.EqualTo(0.55f).Within(_tolerance));
            Assert.That(cadence.IntervalFor(5.2f, false, true), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(cadence.IntervalFor(1.5f, true, false), Is.EqualTo(1f).Within(_tolerance));
            Assert.That(cadence.IntervalFor(0.05f, false, false), Is.EqualTo(float.PositiveInfinity), "standing still never steps");
            Assert.That(cadence.IntervalFor(0f, false, false), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void TheIntervalUsesTheConfiguredStride()
        {
            var cadence = new FootstepCadence(new FootstepCadenceSpec(walkStride: 1f, sprintStride: 3f, crouchStride: 0.5f));

            Assert.That(cadence.IntervalFor(2f, false, false), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(cadence.IntervalFor(2f, false, true), Is.EqualTo(1.5f).Within(_tolerance));
            Assert.That(cadence.IntervalFor(2f, true, false), Is.EqualTo(0.25f).Within(_tolerance));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TheIntervalRejectsABadSpeed(float speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootstepCadence().IntervalFor(speed, false, false));
        }

        [Test]
        public void TheFirstStepSoundsAfterHalfAStrideAndThenEveryStride()
        {
            var cadence = new FootstepCadence();

            Assert.That(cadence.Advance(1.1f, 0f, 0.5f, true, false, false), Is.EqualTo(new FootstepCue(FootstepCueKind.Footstep, 0.6f)));
            Assert.That(cadence.Progress, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(cadence.Advance(1.1f, 0f, 0.5f, true, false, false), Is.EqualTo(FootstepCue.None));
            Assert.That(cadence.Advance(1.1f, 0f, 0.5f, true, false, false), Is.EqualTo(new FootstepCue(FootstepCueKind.Footstep, 0.6f)));
        }

        [Test]
        public void CrouchingAndSprintingUseTheirOwnStrideAndVolume()
        {
            var crouch = new FootstepCadence();
            var sprint = new FootstepCadence();

            Assert.That(crouch.Advance(0.75f, 0f, 0.5f, true, true, false), Is.EqualTo(new FootstepCue(FootstepCueKind.Footstep, 0.2f)));
            Assert.That(sprint.Advance(1.3f, 0f, 0.25f, true, false, true), Is.EqualTo(new FootstepCue(FootstepCueKind.Footstep, 0.85f)));
        }

        [Test]
        public void AConfiguredStrideAndVolumeAreUsed()
        {
            var configured = new FootstepCadence(new FootstepCadenceSpec(walkStride: 1f, walkVolume: 0.3f));
            var defaults = new FootstepCadence();

            Assert.That(configured.Advance(0.5f, 0f, 0.25f, true, false, false), Is.EqualTo(new FootstepCue(FootstepCueKind.Footstep, 0.3f)));
            Assert.That(defaults.Advance(0.5f, 0f, 0.25f, true, false, false), Is.EqualTo(FootstepCue.None));
        }

        [Test]
        public void ALongFrameSoundsOnceAndCarriesTheRemainder()
        {
            var cadence = new FootstepCadence();

            // 0.5 + 2.75 / 2.2 = 1.75
            Assert.That(cadence.Advance(2.75f, 0f, 0.5f, true, false, false).Kind, Is.EqualTo(FootstepCueKind.Footstep));
            Assert.That(cadence.Progress, Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void StoppingForAMomentKeepsTheProgressButStoppingLongerResetsIt()
        {
            var cadence = new FootstepCadence();
            cadence.Advance(1.1f, 0f, 0.5f, true, false, false);
            cadence.Advance(0.55f, 0f, 0.25f, true, false, false);
            Assert.That(cadence.Progress, Is.EqualTo(0.25f).Within(_tolerance));

            cadence.Advance(0f, 0f, 0.1f, true, false, false);
            Assert.That(cadence.Progress, Is.EqualTo(0.25f).Within(_tolerance), "one still frame keeps the stride");

            cadence.Advance(0f, 0f, 0.1f, true, false, false);
            Assert.That(cadence.Progress, Is.EqualTo(0.5f), "0.2 s still is past StopSeconds");
        }

        [Test]
        public void TheConfiguredStillSpeedStopSecondsAndFirstStepAreUsed()
        {
            var cadence = new FootstepCadence(new FootstepCadenceSpec(stillSpeed: 1f, stopSeconds: 0.3f, firstStepProgress: 0.9f));
            Assert.That(cadence.Progress, Is.EqualTo(0.9f));

            // 0.44 / 2.2 = 0.2 進むので、既定の 0.5 からなら鳴らないが 0.9 からなら鳴る
            Assert.That(cadence.Advance(0.44f, 0f, 0.1f, true, false, false).Kind, Is.EqualTo(FootstepCueKind.Footstep));
            Assert.That(cadence.Advance(0.44f, 0f, 0.1f, true, false, false), Is.EqualTo(FootstepCue.None));
            var moved = cadence.Progress;

            // 0.5 m/s は既定では歩きだが、設定した 1 m/s より遅いので止まっている扱い
            cadence.Advance(0.1f, 0f, 0.2f, true, false, false);
            Assert.That(cadence.Progress, Is.EqualTo(moved), "0.2 s is short of the configured 0.3 s");
            cadence.Advance(0.1f, 0f, 0.2f, true, false, false);
            Assert.That(cadence.Progress, Is.EqualTo(0.9f));
            Assert.That(cadence.IntervalFor(0.5f, false, false), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void TheConfiguredTeleportDistanceIsUsed()
        {
            var shortJump = new FootstepCadence(new FootstepCadenceSpec(teleportDistance: 2f));
            var defaults = new FootstepCadence();

            Assert.That(shortJump.Advance(3f, 0f, 0.5f, true, false, false), Is.EqualTo(FootstepCue.None));
            Assert.That(shortJump.Progress, Is.EqualTo(0.5f));
            Assert.That(defaults.Advance(3f, 0f, 0.5f, true, false, false).Kind, Is.EqualTo(FootstepCueKind.Footstep));
        }

        [Test]
        public void TheConfiguredSprintSpeedRatioIsUsed()
        {
            var cadence = new FootstepCadence(new FootstepCadenceSpec(sprintSpeedRatio: 1.5f));

            Assert.That(cadence.IsSprintingBySpeed(5f, 4f), Is.False);
            Assert.That(cadence.IsSprintingBySpeed(6.5f, 4f), Is.True);
        }

        [Test]
        public void ATeleportSoundsNothingAndStartsOver()
        {
            var cadence = new FootstepCadence();
            cadence.Advance(1.1f, 0f, 0.5f, true, false, false);

            Assert.That(cadence.Advance(6f, 0f, 0.1f, true, false, false), Is.EqualTo(FootstepCue.None));
            Assert.That(cadence.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheFirstGroundedFrameIsNotALanding()
        {
            var cadence = new FootstepCadence();

            Assert.That(cadence.Advance(0f, -1f, 0.05f, true, false, false), Is.EqualTo(FootstepCue.None));
        }

        [Test]
        public void AHardFallLandsAtFullVolumeAndWaitsAWholeStride()
        {
            var cadence = new FootstepCadence();
            cadence.Advance(0f, 0f, 0.1f, true, false, false);

            Assert.That(cadence.Advance(0f, -0.65f, 0.05f, false, false, false), Is.EqualTo(FootstepCue.None));
            var landing = cadence.Advance(0f, -0.13f, 0.01f, true, false, false);

            // 13 m/s は強い着地 (12 m/s) を超えるので最大の音量
            Assert.That(landing.Kind, Is.EqualTo(FootstepCueKind.Landing));
            Assert.That(landing.Volume, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(cadence.Progress, Is.EqualTo(0f));
        }

        [Test]
        public void AFallSlowerThanTheMinimumIsNotALanding()
        {
            var cadence = new FootstepCadence();
            cadence.Advance(0f, 0f, 0.1f, true, false, false);
            cadence.Advance(0f, -0.1f, 0.05f, false, false, false);

            Assert.That(cadence.Advance(0f, 0f, 0.05f, true, false, false), Is.EqualTo(FootstepCue.None));
        }

        [TestCase(0f, 0f)]
        [TestCase(2.4f, 0f)]
        [TestCase(2.5f, 0.35f)]
        [TestCase(7.25f, 0.675f)]
        [TestCase(12f, 1f)]
        [TestCase(40f, 1f)]
        public void TheLandingVolumeRisesFromTheMinimumToFull(float fallSpeed, float expected)
        {
            Assert.That(new FootstepCadence().LandingVolume(fallSpeed), Is.EqualTo(expected).Within(_tolerance));
        }

        [Test]
        public void TheLandingVolumeUsesTheConfiguredSpeeds()
        {
            var cadence = new FootstepCadence(new FootstepCadenceSpec(minLandingFallSpeed: 1f, hardLandingFallSpeed: 3f, minLandingVolume: 0.5f));

            Assert.That(cadence.LandingVolume(0.9f), Is.EqualTo(0f));
            Assert.That(cadence.LandingVolume(2f), Is.EqualTo(0.75f).Within(_tolerance));
            Assert.That(cadence.LandingVolume(3f), Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void SprintingIsJudgedWithSomeRoomOverTheWalkSpeed()
        {
            var cadence = new FootstepCadence();

            Assert.That(cadence.IsSprintingBySpeed(4.5f, 4f), Is.True);
            Assert.That(cadence.IsSprintingBySpeed(4.3f, 4f), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => cadence.IsSprintingBySpeed(4f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => cadence.IsSprintingBySpeed(-1f, 4f));
        }

        [Test]
        public void AdvanceRejectsBadMovesAndIgnoresAZeroFrame()
        {
            var cadence = new FootstepCadence();

            Assert.Throws<ArgumentOutOfRangeException>(() => cadence.Advance(-1f, 0f, 0.1f, true, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => cadence.Advance(0f, float.NaN, 0.1f, true, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => cadence.Advance(0f, 0f, -0.1f, true, false, false));
            Assert.That(cadence.Advance(1f, 0f, 0f, true, false, false), Is.EqualTo(FootstepCue.None));
            Assert.That(cadence.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheSpecRejectsBadValues()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new FootstepCadence(null));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(walkStride: 0f)).ParamName,
                Is.EqualTo("walkStride"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(crouchVolume: 1.5f)).ParamName,
                Is.EqualTo("crouchVolume"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(minLandingFallSpeed: 5f, hardLandingFallSpeed: 5f)).ParamName,
                Is.EqualTo("hardLandingFallSpeed"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(stillSpeed: 0f)).ParamName,
                Is.EqualTo("stillSpeed"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(teleportDistance: 0f)).ParamName,
                Is.EqualTo("teleportDistance"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(firstStepProgress: 1.5f)).ParamName,
                Is.EqualTo("firstStepProgress"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(stopSeconds: -0.1f)).ParamName,
                Is.EqualTo("stopSeconds"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCadenceSpec(sprintSpeedRatio: 0f)).ParamName,
                Is.EqualTo("sprintSpeedRatio"));
        }

        [Test]
        public void ACueHoldsItsKindAndVolume()
        {
            var cue = new FootstepCue(FootstepCueKind.Landing, 0.5f);

            Assert.That(cue.HasSound, Is.True);
            Assert.That(FootstepCue.None.HasSound, Is.False);
            Assert.That(cue.ToString(), Is.EqualTo("Landing volume=0.50"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCue(FootstepCueKind.None, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCue(FootstepCueKind.Footstep, 1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FootstepCue((FootstepCueKind)9, 0.5f));
        }
    }
}

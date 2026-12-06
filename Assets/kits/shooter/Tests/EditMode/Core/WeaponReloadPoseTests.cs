using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class WeaponReloadPoseTests
    {
        private static readonly WeaponReloadPoseSpec _spec = WeaponReloadPoseSpec.Default;

        [Test]
        public void TheDefaultsAreTheTunedValuesAndBadOnesAreRejected()
        {
            Assert.That(_spec.EaseFraction, Is.EqualTo(0.28f));
            Assert.That(_spec.MagazineOutProgress, Is.EqualTo(0.16f));
            Assert.That(_spec.MagazineInProgress, Is.EqualTo(0.5f));
            Assert.That(_spec.BumpHalfWidth, Is.EqualTo(0.06f));
            Assert.That(_spec.YankFraction, Is.EqualTo(0.08f));
            Assert.That(_spec.RegripProgress, Is.EqualTo(0.68f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponReloadPoseSpec(magazineOutProgress: 0.6f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponReloadPoseSpec(regripProgress: 0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponReloadPoseSpec(bumpHalfWidth: 0f));
            Assert.Throws<ArgumentNullException>(() => WeaponReloadPose.Depth(null, true, false, 0.5f));
        }

        [Test]
        public void HoldsStillWhenNotReloading()
        {
            Assert.That(WeaponReloadPose.Depth(_spec, false, false, 0.5f), Is.EqualTo(0f));
            Assert.That(WeaponReloadPose.Bump(_spec, false, false, _spec.MagazineInProgress), Is.EqualTo(0f));
        }

        [Test]
        public void MagazineReloadReturnsBeforeItEnds()
        {
            Assert.That(WeaponReloadPose.Depth(_spec, true, false, 0.5f), Is.EqualTo(1f));
            Assert.That(WeaponReloadPose.Depth(_spec, true, false, 0.95f), Is.EqualTo(0f));
        }

        [Test]
        public void PerRoundReloadStaysLoweredBetweenRounds()
        {
            Assert.That(WeaponReloadPose.Depth(_spec, true, true, 0.99f), Is.EqualTo(1f));
            Assert.That(WeaponReloadPose.Depth(_spec, true, true, 0f), Is.EqualTo(1f));
        }

        [TestCase(false, WeaponReloadPoseSpec.DefaultMagazineOutProgress, 1f)]
        [TestCase(false, WeaponReloadPoseSpec.DefaultMagazineInProgress, 1f)]
        [TestCase(false, 0.33f, 0f)]
        [TestCase(true, 0.5f, 1f)]
        [TestCase(true, 0f, 0f)]
        public void BumpsWhenTheHandMeetsTheGun(bool perRound, float progress, float expected)
        {
            Assert.That(WeaponReloadPose.Bump(_spec, true, perRound, progress), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void IgnoresProgressThatIsNotANumber()
        {
            Assert.That(WeaponReloadPose.Depth(_spec, true, false, float.NaN), Is.EqualTo(0f));
            Assert.That(WeaponReloadPose.Bump(_spec, true, false, float.NaN), Is.EqualTo(0f));
        }

        [Test]
        public void LeftHandSupportsTheGunBeforeAndAfterAReload()
        {
            Assert.That(WeaponReloadPose.MagazineHand(_spec, false, false, 0.5f), Is.EqualTo(0f));
            Assert.That(WeaponReloadPose.MagazineHand(_spec, true, false, 0f), Is.EqualTo(0f));
            Assert.That(WeaponReloadPose.MagazineHand(_spec, true, false, 1f), Is.EqualTo(0f));
            Assert.That(WeaponReloadPose.HandAway(_spec, false, true, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void LeftHandIsOnTheMagazineAsItComesOutAndGoesIn()
        {
            foreach (var progress in new[] { _spec.MagazineOutProgress, _spec.MagazineInProgress })
            {
                Assert.That(WeaponReloadPose.MagazineHand(_spec, true, false, progress), Is.EqualTo(1f).Within(1e-4f));
                Assert.That(WeaponReloadPose.HandAway(_spec, true, false, progress), Is.EqualTo(0f).Within(1e-4f));
            }
        }

        [Test]
        public void LeftHandLeavesTheGunBetweenMagazinesAndBetweenRounds()
        {
            var between = (_spec.MagazineOutProgress + _spec.MagazineInProgress) / 2f;
            Assert.That(WeaponReloadPose.HandAway(_spec, true, false, between), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(WeaponReloadPose.HandAway(_spec, true, true, 0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(WeaponReloadPose.HandAway(_spec, true, true, 0.5f), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void TheConfiguredTimingMovesTheBumps()
        {
            var spec = new WeaponReloadPoseSpec(magazineOutProgress: 0.2f, magazineInProgress: 0.6f, regripProgress: 0.8f);

            Assert.That(WeaponReloadPose.Bump(spec, true, false, 0.2f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(WeaponReloadPose.Bump(spec, true, false, 0.6f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(WeaponReloadPose.Bump(spec, true, false, 0.5f), Is.EqualTo(0f));
        }
    }
}

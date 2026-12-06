using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class WeaponRunHoldTests
    {
        private const PlayerActionConditions _running = PlayerActionConditions.Sprinting | PlayerActionConditions.Grounded;

        private static readonly WeaponRunHoldSpec _spec = WeaponRunHoldSpec.Default;

        [Test]
        public void TheDefaultsAreTheTunedValuesAndBadOnesAreRejected()
        {
            Assert.That(_spec.FullStrideMeters, Is.EqualTo(0.6f));
            Assert.That(_spec.FullSwingSpeed, Is.EqualTo(5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponRunHoldSpec(fullStrideMeters: 0f));
            Assert.Throws<ArgumentNullException>(() => WeaponRunHold.Strength(null, 1f));
            Assert.Throws<ArgumentNullException>(() => WeaponRunHold.Swing(null, 1f));
        }

        [TestCase(_running, true)]
        [TestCase(PlayerActionConditions.Grounded, false)]
        [TestCase(PlayerActionConditions.Sprinting, true)]
        [TestCase(_running | PlayerActionConditions.Firing, false)]
        [TestCase(_running | PlayerActionConditions.Aiming, false)]
        [TestCase(_running | PlayerActionConditions.Reloading, false)]
        [TestCase(_running | PlayerActionConditions.Sliding, false)]
        public void HoldsOnlyWhileRunningWithoutUsingTheGun(PlayerActionConditions flags, bool holds)
        {
            Assert.That(WeaponRunHold.Holds(State(flags)), Is.EqualTo(holds));
        }

        [TestCase(PlayerActionConditions.Grounded, true)]
        [TestCase(PlayerActionConditions.Aiming, false)]
        [TestCase(PlayerActionConditions.Firing, false)]
        public void SwingsWhileMovingWithoutUsingTheWeapon(PlayerActionConditions flags, bool swings)
        {
            Assert.That(WeaponRunHold.Swings(State(flags)), Is.EqualTo(swings));
        }

        [TestCase(0f, 0f)]
        [TestCase(WeaponRunHoldSpec.DefaultFullSwingSpeed, 1f)]
        [TestCase(8f, 1f)]
        [TestCase(float.NaN, 0f)]
        public void SwingsHarderWhenFaster(float speed, float strength)
        {
            Assert.That(WeaponRunHold.Strength(_spec, speed), Is.EqualTo(strength).Within(1e-4f));
        }

        [TestCase(0f, 0f)]
        [TestCase(WeaponRunHoldSpec.DefaultFullStrideMeters, -1f)]
        [TestCase(-WeaponRunHoldSpec.DefaultFullStrideMeters, 1f)]
        [TestCase(-5f, 1f)]
        [TestCase(float.NaN, 0f)]
        public void SwingsTowardTheFootInFront(float leftFootAhead, float swing)
        {
            Assert.That(WeaponRunHold.Swing(_spec, leftFootAhead), Is.EqualTo(swing).Within(1e-4f));
        }

        private static PlayerActionState State(PlayerActionConditions flags)
        {
            return new PlayerActionState(flags, 0f, null, ShoulderSide.Right, ViewMode.ThirdPerson, "rifle", 0f);
        }
    }
}

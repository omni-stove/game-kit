using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VehicleCombatSpecTests
    {
        private static readonly VehicleSeatSpec[] _threeSeats =
        {
            new VehicleSeatSpec(VehicleSeatRole.Driver),
            new VehicleSeatSpec(VehicleSeatRole.Passenger, VehicleSeatPose.Seated, VehicleCameraView.Seat, 120f),
            new VehicleSeatSpec(VehicleSeatRole.Gunner, VehicleSeatPose.Standing),
        };

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static int[] Indices(params int[] indices) => indices;

        private static VehicleSpec Jeep() => new VehicleSpec("jeep", 800, _threeSeats);

        [Test]
        public void KeepsTheVehicleAndItsWeapons()
        {
            var vehicle = Jeep();
            var combat = new VehicleCombatSpec(vehicle, new[] { new VehicleWeaponSpec("mg", 2, -90f, 90f, -5f, 45f, 120f) });

            Assert.That(combat.Vehicle, Is.SameAs(vehicle));
            Assert.That(combat.Weapons.Count, Is.EqualTo(1));
            Assert.That(combat.Weapons[0].WeaponId, Is.EqualTo("mg"));
            Assert.That(combat.WeaponsOfSeat(2), Is.EqualTo(Indices(0)));
            Assert.That(combat.WeaponsOfSeat(0), Is.Empty);
        }

        [Test]
        public void DefaultsLeaveWeaponsEmptyAndExplodeWithTheDefaultBlast()
        {
            var combat = new VehicleCombatSpec(Jeep());

            Assert.That(combat.Weapons, Is.Empty);
            Assert.That(combat.WreckExplosion.Damage.MaxDamage, Is.EqualTo(150));
            Assert.That(combat.WreckExplosion.Damage.Radius, Is.EqualTo(8f));
            Assert.That(combat.WreckExplosion.Damage.FullDamageRadius, Is.EqualTo(2f));
            Assert.That(combat.WreckExplosion.StructureDamageAtCenter, Is.EqualTo(150));
            Assert.That(VehicleCombatSpec.ExplosionWeaponId, Is.EqualTo("vehicle"));
        }

        [Test]
        public void KeepsTheGivenWreckExplosion()
        {
            var explosion = new ExplosionSpec(new ExplosionDamage(300, 12f, 3f), 400);

            Assert.That(new VehicleCombatSpec(Jeep(), wreckExplosion: explosion).WreckExplosion, Is.SameAs(explosion));
        }

        [Test]
        public void WeaponsMustBeOperatedFromAnExistingSeat()
        {
            var car = new VehicleSpec("car", 100, new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) });

            Assert.Throws<ArgumentNullException>(() => new VehicleCombatSpec(null));
            Assert.Throws<ArgumentException>(() => new VehicleCombatSpec(car, new[] { new VehicleWeaponSpec("mg", 1) }));
            Assert.Throws<ArgumentException>(() => new VehicleCombatSpec(car, new VehicleWeaponSpec[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleCombatSpec(car).WeaponsOfSeat(1));
        }

        [Test]
        public void WeaponSpecDefaultsAndValidation()
        {
            var weapon = new VehicleWeaponSpec("mg", 0);

            Assert.That(weapon.YawMinDegrees, Is.EqualTo(VehicleWeaponSpec.DefaultYawMinDegrees));
            Assert.That(weapon.YawMaxDegrees, Is.EqualTo(VehicleWeaponSpec.DefaultYawMaxDegrees));
            Assert.That(weapon.PitchMinDegrees, Is.EqualTo(VehicleWeaponSpec.DefaultPitchMinDegrees));
            Assert.That(weapon.PitchMaxDegrees, Is.EqualTo(VehicleWeaponSpec.DefaultPitchMaxDegrees));
            Assert.That(weapon.TurnSpeedDegreesPerSecond, Is.EqualTo(VehicleWeaponSpec.DefaultTurnSpeedDegreesPerSecond));

            Assert.Throws<ArgumentException>(() => new VehicleWeaponSpec(" ", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleWeaponSpec("mg", -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleWeaponSpec("mg", 0, 10f, -10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleWeaponSpec("mg", 0, -181f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleWeaponSpec("mg", 0, 0f, 0f, 10f, -10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleWeaponSpec("mg", 0, 0f, 0f, -91f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VehicleWeaponSpec("mg", 0, turnSpeedDegreesPerSecond: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new VehicleWeaponSpec("mg", 0, turnSpeedDegreesPerSecond: float.PositiveInfinity));
        }

        [Test]
        public void TheSeatFiresTheVehicleWeaponItsOwnWeaponOrNothing()
        {
            var combat = new VehicleCombatSpec(Jeep(), new[] { new VehicleWeaponSpec("mg", 2) });

            Assert.That(combat.FiringOf(0), Is.EqualTo(VehicleSeatFiring.None), "the driver cannot shoot");
            Assert.That(combat.FiringOf(1), Is.EqualTo(VehicleSeatFiring.OwnWeapon));
            Assert.That(combat.FiringOf(2), Is.EqualTo(VehicleSeatFiring.VehicleWeapon));
            Assert.That(new VehicleCombatSpec(Jeep()).FiringOf(2), Is.EqualTo(VehicleSeatFiring.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => combat.FiringOf(3));
        }

        [Test]
        public void AVehicleWeaponOnTheDriverSeatLetsTheDriverShoot()
        {
            var combat = new VehicleCombatSpec(new VehicleSpec("jet", 800, _threeSeats), new[] { new VehicleWeaponSpec("cannon", 0) });

            Assert.That(combat.FiringOf(0), Is.EqualTo(VehicleSeatFiring.VehicleWeapon));
        }

        [Test]
        public void AVehicleWeaponTakesPrecedenceOverTheOwnWeaponArc()
        {
            var combat = new VehicleCombatSpec(Jeep(), new[] { new VehicleWeaponSpec("mg", 1) });

            Assert.That(combat.FiringOf(1), Is.EqualTo(VehicleSeatFiring.VehicleWeapon));
        }

        [Test]
        public void TheDefaultBlastIsTheCoreWreckBlast()
        {
            Assert.That(VehicleCombatSpec.DefaultExplosionMaxDamage, Is.EqualTo(VehicleWreckBlast.DefaultMaxDamage));
            Assert.That(VehicleCombatSpec.DefaultExplosionRadius, Is.EqualTo(VehicleWreckBlast.DefaultRadius));
            Assert.That(VehicleCombatSpec.DefaultExplosionFullDamageRadius, Is.EqualTo(VehicleWreckBlast.DefaultFullDamageRadius));
            Assert.That(VehicleCombatSpec.DefaultExplosionStructureDamage, Is.EqualTo(VehicleWreckBlast.DefaultStructureDamage));
        }

        [Test]
        public void WeaponLogsCarryTheTag()
        {
            Assert.That(VehicleCombatLog.Tag, Is.EqualTo(VehicleLog.Tag));
            Assert.That(
                VehicleCombatLog.Firing("Jeep", "Player", 1, VehicleSeatFiring.OwnWeapon),
                Is.EqualTo("[Vehicle] 'Jeep' firing rider=Player seat=1 with=OwnWeapon"));
            Assert.That(
                VehicleCombatLog.WeaponFired("Jeep", "Player", 2, "mg", -12.54f, 3f, "Dummy", 25, 99),
                Is.EqualTo("[Vehicle] 'Jeep' fire rider=Player seat=2 weapon=mg yaw=-12.5 pitch=3.0 hit=Dummy dmg=25 ammo=99"));
            Assert.That(
                VehicleCombatLog.WeaponFired("Jeep", "Player", 2, "mg", 0f, 0f, null, 0, 0),
                Is.EqualTo("[Vehicle] 'Jeep' fire rider=Player seat=2 weapon=mg yaw=0.0 pitch=0.0 hit=- dmg=0 ammo=0"));
            Assert.That(
                VehicleCombatLog.WeaponFired("Post", "Player", 0, "mg", 0f, 0f, null, 0, 1, 0.3f),
                Is.EqualTo("[Vehicle] 'Post' fire rider=Player seat=0 weapon=mg yaw=0.0 pitch=0.0 hit=- dmg=0 ammo=1 heat=0.30"));
            Assert.That(
                VehicleCombatLog.Overheated("Post", 0, "mg", 1.5f),
                Is.EqualTo("[Vehicle] 'Post' overheated seat=0 weapon=mg lock=1.50"));
            Assert.That(VehicleCombatLog.Cooled("Post", 0, "mg"), Is.EqualTo("[Vehicle] 'Post' cooled seat=0 weapon=mg"));
            Assert.That(
                VehicleCombatLog.BailOut("Jet", "Player", 41.26f, ParachuteOpenVerdict.Open),
                Is.EqualTo("[Vehicle] 'Jet' bail out rider=Player speed=41.3 parachute=Open"));
            Assert.That(VehicleCombatLog.BailOut("Jet", "Player", 0f, null), Is.EqualTo("[Vehicle] 'Jet' bail out rider=Player speed=0.0 parachute=-"));
        }

        [Test]
        public void PartDamageIsScaledWithTheCalculatorsRounding()
        {
            Assert.That(DamageCalculator.Scale(40, 1f), Is.EqualTo(40));
            Assert.That(DamageCalculator.Scale(40, 1.5f), Is.EqualTo(60));
            Assert.That(DamageCalculator.Scale(5, 0.5f), Is.EqualTo(3), "2.5 rounds away from zero");
            Assert.That(DamageCalculator.Scale(1, 0.1f), Is.EqualTo(1), "a hit always does at least 1");
            Assert.That(DamageCalculator.Scale(40, 0f), Is.Zero, "a 0 multiplier makes the part immune");
            Assert.That(DamageCalculator.Scale(0, 2f), Is.Zero);
            Assert.That(DamageCalculator.Scale(int.MaxValue, 2f), Is.EqualTo(int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageCalculator.Scale(-1, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageCalculator.Scale(1, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageCalculator.Scale(1, float.NaN));
        }
    }
}

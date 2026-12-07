using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class MapVehicleArmsTests
    {
        [Test]
        public void TheWeaponsMustMatchTheMountedIds()
        {
            var combat = TestVehicles.Combat(TestVehicles.Spec());
            var other = new WeaponSpec("0a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d", "weapon.other", WeaponCategory.AssaultRifle);

            Assert.That(() => new MapVehicleArms(combat, new[] { other }), Throws.ArgumentException.With.Message.Contains("mounts " + TestVehicles.GunId));
            Assert.That(() => new MapVehicleArms(combat), Throws.ArgumentException.With.Message.Contains("1 weapons but 0"));
            Assert.That(() => new MapVehicleArms(combat, new WeaponSpec[] { null }), Throws.ArgumentException);
            Assert.That(() => new MapVehicleArms(null), Throws.ArgumentNullException);
        }

        [Test]
        public void KeepsTheWeaponsInMountOrderAndTheFlares()
        {
            var jeep = TestVehicles.Jeep(Vector3.Zero, Quaternion.Identity);
            var flares = new MapVehicleCountermeasures(new CountermeasureSpec(), Vector3.Zero, -Vector3.UnitZ);

            var arms = TestVehicles.Arms(jeep, flares);

            Assert.That(arms.Combat.Vehicle, Is.SameAs(jeep.Spec));
            Assert.That(arms.Weapons, Has.Count.EqualTo(1));
            Assert.That(arms.Weapons[0].Id, Is.EqualTo(TestVehicles.GunId));
            Assert.That(arms.Countermeasures, Is.SameAs(flares));
        }

        [Test]
        public void NoArmsMeansNoWeaponsAndNoFlares()
        {
            var spec = TestVehicles.Spec();

            var arms = MapVehicleArms.None(spec);

            Assert.That(arms.Combat.Vehicle, Is.SameAs(spec));
            Assert.That(arms.Combat.Weapons, Is.Empty);
            Assert.That(arms.Weapons, Is.Empty);
            Assert.That(arms.Countermeasures, Is.Null);
        }
    }
}

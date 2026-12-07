using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // core の乗り物に撃ち合いを足す部品 (VehicleCombat) と、乗り物の型が core へ移ったことを確かめる。撃ち合いの振る舞いは VehicleDamageTests が見る。
    public sealed class VehicleCombatTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [TestCase("Shooter.Runtime.Vehicle")]
        [TestCase("Shooter.Runtime.VehicleSeat")]
        [TestCase("Shooter.Runtime.VehicleSeatInput")]
        [TestCase("Shooter.Runtime.VehicleDefinition")]
        [TestCase("Shooter.Runtime.VehiclePart")]
        [TestCase("Shooter.Runtime.VehicleRoute")]
        [TestCase("Shooter.Runtime.VehicleMotorLink")]
        [TestCase("Shooter.Runtime.VehicleImpactDamage")]
        [TestCase("Shooter.Runtime.VehicleDamageEffects")]
        [TestCase("Shooter.Runtime.BotVehicleDriver")]
        [TestCase("Shooter.Runtime.SimpleCarMotor")]
        [TestCase("Shooter.Runtime.SimpleBoatMotor")]
        [TestCase("Shooter.Runtime.SimpleHelicopterMotor")]
        [TestCase("Shooter.Runtime.SimpleHorseMotor")]
        [TestCase("Shooter.Runtime.HorseGaitAnimator")]
        [TestCase("Shooter.Runtime.RiderVisibility")]
        [TestCase("Shooter.Runtime.IVehicleRider")]
        [TestCase("Shooter.Runtime.IVehicleMotor")]
        [TestCase("Shooter.Core.VehicleLog")]
        public void TheVehicleTypesMovedToTheCoreKitAreGoneFromTheShooterKit(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name.StartsWith("Shooter.", StringComparison.Ordinal))
                {
                    Assert.That(assembly.GetType(fullName, false), Is.Null, $"{assembly.GetName().Name} still has {fullName}");
                }
            }
        }

        [Test]
        public void TheWeaponPartsStayInTheShooterKit()
        {
            foreach (var type in new[] { typeof(VehicleCombat), typeof(VehicleWeaponMount), typeof(MountedGun), typeof(VehicleCountermeasures) })
            {
                Assert.That(type.Assembly.GetName().Name, Is.EqualTo("Shooter.Runtime"), type.Name);
                Assert.That(type.Namespace, Is.EqualTo("Shooter.Runtime"), type.Name);
            }

            Assert.That(typeof(Vehicle).Assembly.GetName().Name, Is.EqualTo("GameKit.Runtime"));
            Assert.That(typeof(IVehicleHull).IsAssignableFrom(typeof(VehicleCombat)), Is.True);
            Assert.That(typeof(IVehicleImpactTarget).IsAssignableFrom(typeof(Damageable)), Is.True);
        }

        [Test]
        public void TheInstallerIsRegisteredAtLoadAndInTheEditor()
        {
            Assert.That(VehicleInstallers.Installers.OfType<VehicleCombatInstaller>().Count(), Is.EqualTo(1));

            var runtime = typeof(VehicleCombatInstaller).GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic);
            var editor = typeof(VehicleCombatInstaller).GetMethod("RegisterInEditor", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(runtime.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute), false), Is.True);
            Assert.That(editor.IsDefined(typeof(UnityEditor.InitializeOnLoadMethodAttribute), false), Is.True);
        }

        [Test]
        public void EveryVehicleGetsOneCombatPartThatIsItsHull()
        {
            var vehicle = NewVehicle("Car");

            vehicle.Configure(new VehicleSpec("car", 300, new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) }));
            var combat = VehicleCombat.Of(vehicle);

            Assert.That(vehicle.GetComponents<VehicleCombat>().Length, Is.EqualTo(1));
            Assert.That(vehicle.Hull, Is.SameAs(combat));
            Assert.That(combat.Vehicle, Is.SameAs(vehicle));
            Assert.That(combat.Damageable.Id, Is.EqualTo("car"), "an empty Damageable takes the vehicle's Id");
            Assert.That(combat.Damageable.Health.Max, Is.EqualTo(300));
            Assert.That(combat.WeaponMounts, Is.Empty);
            Assert.That(combat.Spec.Vehicle, Is.SameAs(vehicle.Spec));
            Assert.That(VehicleCombat.Of(vehicle), Is.SameAs(combat));
            Assert.Throws<ArgumentNullException>(() => VehicleCombat.Of(null));
        }

        [Test]
        public void ADamageableIdSetInTheSceneIsKept()
        {
            var vehicle = NewVehicle("Car");
            var damageable = vehicle.gameObject.AddComponent<Damageable>();
            damageable.Initialize("scene-car", 100);

            vehicle.Configure(new VehicleSpec("car", 300, new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) }));

            Assert.That(VehicleCombat.Of(vehicle).Damageable, Is.SameAs(damageable));
            Assert.That(damageable.Id, Is.EqualTo("scene-car"));
            Assert.That(damageable.Health.Max, Is.EqualTo(300));
        }

        [Test]
        public void TheCombatSpecFollowsTheVehicleAndKeepsTheBlast()
        {
            var vehicle = NewVehicle("Car");
            var blast = new ExplosionSpec(new ExplosionDamage(90, 6f, 1f), 40);
            var seats = new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) };
            vehicle.Configure(new VehicleCombatSpec(new VehicleSpec("car", 300, seats), null, blast));

            vehicle.Configure(new VehicleSpec("car-2", 200, seats));
            var combat = VehicleCombat.Of(vehicle).Spec;

            Assert.That(combat.Vehicle.Id, Is.EqualTo("car-2"));
            Assert.That(combat.WreckExplosion, Is.SameAs(blast), "configuring only the vehicle keeps the blast");
            Assert.Throws<ArgumentException>(
                () => vehicle.Configure(new VehicleCombatSpec(new VehicleSpec("car", 300, seats), new[] { new VehicleWeaponSpec("rifle", 0) })),
                "the weapons must match the mounts");
        }

        [Test]
        public void ConfiguringTheDefinitionAgainBringsBackTheDefinitionsBlast()
        {
            var vehicle = NewVehicle("Car");
            var definition = NewDefinition();
            var seats = new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) };
            var blast = new ExplosionSpec(new ExplosionDamage(90, 6f, 1f), 40);
            vehicle.Configure(definition);
            vehicle.Configure(new VehicleCombatSpec(new VehicleSpec("car", 300, seats), null, blast));
            Assert.That(VehicleCombat.Of(vehicle).Spec.WreckExplosion, Is.SameAs(blast));

            vehicle.Configure(vehicle.Definition);

            Assert.That(VehicleCombat.Of(vehicle).Spec.WreckExplosion, Is.Not.SameAs(blast));
            Assert.That(VehicleCombat.Of(vehicle).Spec.WreckExplosion.Damage.MaxDamage, Is.EqualTo(definition.ExplosionMaxDamage));
        }

        [Test]
        public void ConfiguringAChangedDefinitionAgainReadsTheNewBlast()
        {
            var vehicle = NewVehicle("Car");
            var definition = NewDefinition();
            vehicle.Configure(definition);
            Assert.That(VehicleCombat.Of(vehicle).Spec.WreckExplosion.Damage.MaxDamage, Is.EqualTo(definition.ExplosionMaxDamage));

            definition.ExplosionMaxDamage = 300;
            vehicle.Configure(definition);

            Assert.That(VehicleCombat.Of(vehicle).Spec.WreckExplosion.Damage.MaxDamage, Is.EqualTo(300));
        }

        [Test]
        public void AVehicleWithSoundMountsPassesTheLoadCheck()
        {
            var vehicle = NewArmedVehicle("Jeep", out _);

            var combat = VehicleCombat.Of(vehicle);

            Assert.That(combat.TryValidate(), Is.True);
            Assert.That(combat.Problem, Is.Null);
            Assert.That(vehicle.IsLive, Is.True);
        }

        [TestCase("_yawMinDegrees", 30f, "_yawMaxDegrees", -30f, "yaw range")]
        [TestCase("_pitchMinDegrees", 20f, "_pitchMaxDegrees", -20f, "pitch range")]
        public void AMountWhoseRangeIsReversedStopsTheVehicleAtLoad(string minField, float min, string maxField, float max, string reason)
        {
            var vehicle = NewArmedVehicle("Jeep", out var gun);
            var serialized = new UnityEditor.SerializedObject(gun);
            serialized.FindProperty(minField).floatValue = min;
            serialized.FindProperty(maxField).floatValue = max;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            gun.SetWeapon(TestWeapons.HandgunSpec());
            var combat = VehicleCombat.Of(vehicle);

            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("[Vehicle] 'Jeep' の武器の取り付け口の値を使えないので、乗れないようにします: ") + ".*" + reason));
            Assert.That(combat.TryValidate(), Is.False);

            Assert.That(combat.Problem, Does.Contain(reason));
            Assert.That(vehicle.enabled, Is.False);
            Assert.That(vehicle.IsLive, Is.False);
            Assert.That(Vehicle.Active, Has.No.Member(vehicle), "a rider looking for a vehicle to board does not find it");
        }

        [Test]
        public void AMountOperatedFromAMissingSeatStopsTheVehicleAtLoad()
        {
            var vehicle = NewArmedVehicle("Jeep", out var gun);
            var serialized = new UnityEditor.SerializedObject(gun);
            serialized.FindProperty("_seatIndex").intValue = 3;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            gun.SetWeapon(TestWeapons.HandgunSpec());
            var combat = VehicleCombat.Of(vehicle);

            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("[Vehicle] 'Jeep' の武器の取り付け口の値を使えないので") + ".*from seat 3 but the vehicle has 1 seats"));
            Assert.That(combat.TryValidate(), Is.False);

            Assert.That(combat.Problem, Does.Contain("seat 3"));
            Assert.That(vehicle.IsLive, Is.False);
        }

        [Test]
        public void AMountWithoutAWeaponStopsTheVehicleAtLoad()
        {
            var root = new GameObject("Jeep");
            _created.Add(root);
            new GameObject("Driver").AddComponent<VehicleSeat>().transform.SetParent(root.transform, false);
            new GameObject("Gun").AddComponent<VehicleWeaponMount>().transform.SetParent(root.transform, false);
            var vehicle = root.AddComponent<Vehicle>();
            var combat = VehicleCombat.Of(vehicle);

            LogAssert.Expect(LogType.Error, "[Vehicle] 'Jeep' の武器 'Gun' に WeaponDefinition がありません。");
            Assert.That(combat.TryValidate(), Is.False);

            Assert.That(vehicle.IsLive, Is.False);
        }

        [Test]
        public void ChangingAMountsWeaponRebuildsTheSpecAndKeepsTheBlast()
        {
            var vehicle = NewArmedVehicle("Jeep", out var gun);
            var blast = new ExplosionSpec(new ExplosionDamage(90, 6f, 1f), 40);
            vehicle.Configure(new VehicleCombatSpec(
                new VehicleSpec("jeep", 300, new[] { new VehicleSeatSpec(VehicleSeatRole.Gunner) }),
                new[] { new VehicleWeaponSpec(TestWeapons.HandgunId, 0, -60f, 60f, -10f, 25f, 120f) },
                blast));
            var combat = VehicleCombat.Of(vehicle);
            var before = combat.Spec;
            var changes = 0;
            combat.WeaponsChanged += _ => changes++;

            gun.SetWeapon(TestWeapons.LauncherSpec());
            var after = combat.Spec;

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(after, Is.Not.SameAs(before));
            Assert.That(after.Weapons[0].WeaponId, Is.EqualTo(TestWeapons.LauncherId));
            Assert.That(after.Weapons[0].YawMinDegrees, Is.EqualTo(-60f), "the mount keeps the range it was configured with");
            Assert.That(after.Weapons[0].SeatIndex, Is.EqualTo(0));
            Assert.That(after.Vehicle, Is.SameAs(before.Vehicle));
            Assert.That(after.WreckExplosion, Is.SameAs(blast));
            Assert.That(combat.Spec, Is.SameAs(after), "the rebuilt spec is kept until something changes again");
        }

        [Test]
        public void ConfiguringWithACatalogTellsOnceAfterAllWeaponsAreSet()
        {
            var vehicle = NewArmedVehicle("Jeep", out var gun);
            var combat = VehicleCombat.Of(vehicle);
            var seen = new List<string>();
            combat.WeaponsChanged += c => seen.Add(c.Spec.Weapons[0].WeaponId);
            var catalog = new WeaponCatalog(new[] { TestWeapons.HandgunSpec(), TestWeapons.LauncherSpec() });

            vehicle.Configure(
                new VehicleCombatSpec(
                    new VehicleSpec("jeep", 300, new[] { new VehicleSeatSpec(VehicleSeatRole.Gunner) }),
                    new[] { new VehicleWeaponSpec(TestWeapons.LauncherId, 0) }),
                catalog);

            Assert.That(seen, Is.EqualTo(new[] { TestWeapons.LauncherId }));
            Assert.That(gun.WeaponSpec.Id, Is.EqualTo(TestWeapons.LauncherId));
        }

        private Vehicle NewArmedVehicle(string name, out VehicleWeaponMount gun)
        {
            var root = new GameObject(name);
            _created.Add(root);
            new GameObject("Gunner").AddComponent<VehicleSeat>().transform.SetParent(root.transform, false);
            gun = new GameObject("Gun").AddComponent<VehicleWeaponMount>();
            gun.transform.SetParent(root.transform, false);
            gun.SetWeapon(TestWeapons.HandgunSpec());
            return root.AddComponent<Vehicle>();
        }

        private VehicleDefinition NewDefinition()
        {
            var definition = ScriptableObject.CreateInstance<VehicleDefinition>();
            _created.Add(definition);
            definition.Id = "car";
            definition.MaxHealth = 100;
            return definition;
        }

        private Vehicle NewVehicle(string name)
        {
            var root = new GameObject(name);
            _created.Add(root);
            new GameObject("Driver").AddComponent<VehicleSeat>().transform.SetParent(root.transform, false);
            return root.AddComponent<Vehicle>();
        }
    }
}

using System.Collections.Generic;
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
    // 胴・左右の翼・尾翼・エンジンを箱で作った機体を、上から撃って部位を削る。物理は進めない。
    // 部位の壊れ方そのものは core の AircraftPartDamageTests が確かめるので、ここは弾が乗り物の体力 (VehicleCombat) を通って部位に届くことを見る。
    public sealed class AircraftPartDamageTests
    {
        private const float Epsilon = 1e-4f;

        private readonly List<Object> _created = new List<Object>();
        private readonly List<AircraftPartBrokenInfo> _broken = new List<AircraftPartBrokenInfo>();
        private Vehicle _vehicle;
        private AircraftPartDamage _parts;
        private Transform _leftWing;

        [SetUp]
        public void SetUp()
        {
            var root = Track(new GameObject("Plane"));
            AddBox(root.transform, "Fuselage", Vector3.zero, new Vector3(1f, 1f, 6f));
            _leftWing = AddPart(root.transform, "WingLeft", AircraftDamageSpec.DefaultLeftWingId, new Vector3(-3f, 0f, 0f), new Vector3(4f, 0.2f, 1.5f));
            AddPart(root.transform, "WingRight", AircraftDamageSpec.DefaultRightWingId, new Vector3(3f, 0f, 0f), new Vector3(4f, 0.2f, 1.5f));
            AddPart(root.transform, "Tail", AircraftDamageSpec.DefaultTailId, new Vector3(0f, 0.5f, -3.5f), new Vector3(0.2f, 1f, 1f));
            AddPart(root.transform, "Engine", AircraftDamageSpec.DefaultEngineId, new Vector3(0f, 0f, 3.5f), new Vector3(1f, 1f, 1f));
            new GameObject("Pilot").AddComponent<VehicleSeat>().transform.SetParent(root.transform, false);

            _vehicle = root.AddComponent<Vehicle>();
            var motor = root.AddComponent<SimpleAircraftMotor>();
            motor.Body.useGravity = false;
            motor.Body.isKinematic = true;
            _vehicle.Configure(new VehicleSpec(
                "plane",
                5000,
                new[] { new VehicleSeatSpec(VehicleSeatRole.Driver) },
                parts: new[]
                {
                    new VehiclePartSpec(AircraftDamageSpec.DefaultLeftWingId, 1f),
                    new VehiclePartSpec(AircraftDamageSpec.DefaultRightWingId, 1f),
                    new VehiclePartSpec(AircraftDamageSpec.DefaultTailId, 1f),
                    new VehiclePartSpec(AircraftDamageSpec.DefaultEngineId, 2f),
                }));

            _parts = root.AddComponent<AircraftPartDamage>();
            _parts.Attach(_vehicle);
            AircraftEvents.PartBroken += OnBroken;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            AircraftEvents.PartBroken -= OnBroken;
            _broken.Clear();
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [Test]
        public void ShootingTheLeftWingUntilItBreaksDropsTheLeftLiftAndReportsOnce()
        {
            ShootDown(-3f, 0f, 100);
            ShootDown(-3f, 0f, 100);
            Assert.That(_parts.Damage.Remaining(AircraftDamageSpec.DefaultLeftWingId), Is.EqualTo(100));
            Assert.That(_broken, Is.Empty);

            LogAssert.Expect(LogType.Log, "[Vehicle] 'Plane' part broken part=wing_left effect=LeftLift lift=0.20/1.00 control=1.00 thrust=1.00");
            ShootDown(-3f, 0f, 100);
            ShootDown(-3f, 0f, 100);

            Assert.That(_parts.Condition.LeftLift, Is.EqualTo(AircraftDamageSpec.DefaultMinLift).Within(Epsilon));
            Assert.That(_broken.Count, Is.EqualTo(1), "a broken wing is reported once");
            Assert.That(_broken[0].Position, Is.EqualTo(_leftWing.position));
            Assert.That(VehicleCombat.Of(_vehicle).Damageable.Health.Current, Is.EqualTo(4600), "the hull still takes every shot");
        }

        [Test]
        public void ThePartTakesTheDamageAfterThePartMultiplier()
        {
            ShootDown(0f, 3.5f, 100);

            Assert.That(_parts.Damage.Remaining(AircraftDamageSpec.DefaultEngineId), Is.EqualTo(AircraftDamageSpec.DefaultEngineDurability - 200));
            Assert.That(_parts.Condition.Thrust, Is.EqualTo(50f / AircraftDamageSpec.DefaultEngineDurability).Within(Epsilon));
        }

        [Test]
        public void AHitOnTheFuselageLeavesThePartsAlone()
        {
            ShootDown(0f, 0f, 100);

            Assert.That(VehicleCombat.Of(_vehicle).Damageable.Health.Current, Is.EqualTo(4900));
            Assert.That(_parts.Condition, Is.EqualTo(AircraftCondition.Intact));
        }

        [Test]
        public void ResettingTheVehiclesHealthRepairsTheParts()
        {
            _parts.ApplyPartDamage(AircraftDamageSpec.DefaultTailId, 1000, Vector3.zero);
            Assert.That(_parts.Condition.Control, Is.EqualTo(AircraftDamageSpec.DefaultMinControl).Within(Epsilon));

            VehicleCombat.Of(_vehicle).Damageable.ResetHealth();

            Assert.That(_parts.Condition, Is.EqualTo(AircraftCondition.Intact));
        }

        [Test]
        public void DetachingStopsTheHitsFromReachingTheParts()
        {
            _parts.Detach();

            ShootDown(-3f, 0f, 400);

            Assert.That(_parts.Condition, Is.EqualTo(AircraftCondition.Intact));
        }

        private void ShootDown(float x, float z, int damage)
        {
            var result = Hitscan.Fire(new Vector3(x, 5f, z), Vector3.down, 20f, damage, DamageFalloff.None, null);
            Assert.That(result.Hit, Is.True);
        }

        private void OnBroken(AircraftPartBrokenInfo info)
        {
            _broken.Add(info);
        }

        private static Transform AddPart(Transform parent, string name, string partId, Vector3 center, Vector3 size)
        {
            var box = AddBox(parent, name, center, size);
            box.gameObject.AddComponent<VehiclePart>().PartId = partId;
            return box.transform;
        }

        private static BoxCollider AddBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.transform.localPosition = center;
            box.size = size;
            return box;
        }

        private GameObject Track(GameObject gameObject)
        {
            _created.Add(gameObject);
            return gameObject;
        }
    }
}

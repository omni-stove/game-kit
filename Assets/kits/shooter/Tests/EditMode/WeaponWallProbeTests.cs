using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class WeaponWallProbeTests
    {
        private const float _radius = 0.05f;
        private const float _beyond = 0.05f;

        private static readonly Vector3 _grip = new Vector3(0f, 1.4f, 0f);
        private static readonly Vector3 _muzzle = new Vector3(0f, 1.4f, 0.6f);

        private readonly List<GameObject> _created = new List<GameObject>();
        private WeaponWallProbe _probe;
        private Transform _body;
        private Transform _weapon;

        [SetUp]
        public void SetUp()
        {
            _probe = new WeaponWallProbe();
            var body = Track(new GameObject("Body"));
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.4f;
            _body = body.transform;

            var weapon = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            weapon.name = "Weapon";
            weapon.transform.position = (_grip + _muzzle) * 0.5f;
            weapon.transform.localScale = new Vector3(0.05f, 0.1f, 0.6f);
            _weapon = weapon.transform;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void NoWallMeasuresInfinity()
        {
            Assert.That(Measure(), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void AWallInFrontOfTheMuzzleIsMeasuredFromTheGrip()
        {
            Wall(0.5f);

            Assert.That(Measure(), Is.EqualTo(0.5f - _radius).Within(1e-3f));
        }

        [Test]
        public void AWallPastTheMuzzleAndMarginIsNotSeen()
        {
            Wall(0.6f + _beyond + _radius + 0.1f);

            Assert.That(Measure(), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void TheNearestOfTwoWallsWins()
        {
            Wall(0.55f);
            Wall(0.3f);

            Assert.That(Measure(), Is.EqualTo(0.3f - _radius).Within(1e-3f));
        }

        [Test]
        public void TheBodyAndWeaponOwnCollidersAreNotWalls()
        {
            var arm = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            arm.transform.SetParent(_body, false);
            arm.transform.position = new Vector3(0f, 1.4f, 0.4f);
            arm.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
            Physics.SyncTransforms();

            Assert.That(Measure(), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void WithoutOwnRootsTheBodyCountsAsAWall()
        {
            var distance = _probe.Measure(_grip, _muzzle, _beyond, _radius, ~0, null, null);

            Assert.That(distance, Is.LessThan(0.6f));
        }

        [Test]
        public void TriggersAreNotWalls()
        {
            Wall(0.3f).GetComponent<Collider>().isTrigger = true;
            Physics.SyncTransforms();

            Assert.That(Measure(), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void LayersOutsideTheMaskAreNotWalls()
        {
            var wall = Wall(0.3f);
            wall.layer = 2;
            Physics.SyncTransforms();

            Assert.That(_probe.Measure(_grip, _muzzle, _beyond, _radius, ~(1 << 2), _body, _weapon), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void AWallAlreadyAroundTheGripMeasuresZero()
        {
            Wall(0f);

            Assert.That(Measure(), Is.EqualTo(0f));
        }

        [Test]
        public void ZeroRadiusCastsAThinRay()
        {
            Wall(0.5f);

            Assert.That(_probe.Measure(_grip, _muzzle, _beyond, 0f, ~0, _body, _weapon), Is.EqualTo(0.5f).Within(1e-3f));
        }

        [Test]
        public void ASameGripAndMuzzleMeasuresInfinity()
        {
            Wall(0.3f);

            Assert.That(_probe.Measure(_grip, _grip, _beyond, _radius, ~0, _body, _weapon), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void BadInputsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponWallProbe(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _probe.Measure(_grip, _muzzle, -1f, _radius, ~0, _body, _weapon));
            Assert.Throws<ArgumentOutOfRangeException>(() => _probe.Measure(_grip, _muzzle, _beyond, -1f, ~0, _body, _weapon));
        }

        private float Measure()
        {
            return _probe.Measure(_grip, _muzzle, _beyond, _radius, ~0, _body, _weapon);
        }

        // 手前の面が握りから nearFace の距離に来る、厚さ 0.1 の壁。
        private GameObject Wall(float nearFace)
        {
            var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.name = "Wall";
            wall.transform.position = _grip + new Vector3(0f, 0f, nearFace + 0.05f);
            wall.transform.localScale = new Vector3(2f, 2f, 0.1f);
            Physics.SyncTransforms();
            return wall;
        }

        private GameObject Track(GameObject created)
        {
            _created.Add(created);
            return created;
        }
    }
}

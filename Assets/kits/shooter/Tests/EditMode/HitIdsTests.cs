using System.Collections.Generic;
using GameKit.Core.Surfaces;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class HitIdsTests
    {
        private readonly List<Object> _created = new List<Object>();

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
        public void TheHitboxOwnerIsTheHit()
        {
            var owner = Cube("EnemyArt(Clone)").AddComponent<Damageable>();
            owner.Initialize("B1", 100);

            Assert.That(HitIds.Of(owner, null), Is.EqualTo("B1"));
        }

        [Test]
        public void AColliderUnderADamageableIsThatDamageable()
        {
            var body = Cube("Body");
            body.AddComponent<Damageable>().Initialize("crate-1", 50);
            var lid = Cube("Lid_LOD0");
            lid.transform.SetParent(body.transform, false);

            Assert.That(HitIds.Of(null, lid.GetComponent<Collider>()), Is.EqualTo("crate-1"));
        }

        [Test]
        public void AnythingElseIsItsSurfaceMaterialNotItsName()
        {
            var wall = Cube("Wall_North_07");
            Assert.That(HitIds.Of(null, wall.GetComponent<Collider>()), Is.EqualTo(SurfaceMaterialId.DefaultId));

            wall.AddComponent<SurfaceMaterial>().Id = "concrete";
            Assert.That(HitIds.Of(null, wall.GetComponent<Collider>()), Is.EqualTo("concrete"));
            Assert.That(HitIds.Of(null, null), Is.Null);
        }

        private GameObject Cube(string name)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            _created.Add(cube);
            return cube;
        }
    }
}

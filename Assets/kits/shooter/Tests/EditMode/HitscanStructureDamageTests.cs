using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Runtime.Tests;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Edit Mode でも Physics の問い合わせはコライダーを見つけるので、生成後に SyncTransforms してから撃つ。
    public sealed class HitscanStructureDamageTests
    {
        private static readonly Vector3 _eye = new Vector3(0f, 1.6f, 0f);

        private readonly List<GameObject> _created = new List<GameObject>();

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
        public void HitscanPassesTheBaseDamageToAStructureItHits()
        {
            var structure = CreateStructure("Wall", new Vector3(0f, 1.6f, 5f));

            var result = Hitscan.Fire(_eye, Vector3.forward, 50f, 10, DamageFalloff.None, null);

            Assert.That(result.Hit, Is.True);
            Assert.That(result.Hitbox, Is.Null);
            Assert.That(result.Damage, Is.Zero, "structure damage is not reported as player damage");
            Assert.That(structure.Calls.Count(), Is.EqualTo(1));
            Assert.That(structure.Calls[0].Damage, Is.EqualTo(10));
            Assert.That(structure.Calls[0].Point.z, Is.EqualTo(4.5f).Within(1e-4f));
        }

        [Test]
        public void HitscanPassesTheExplosionRadius()
        {
            var hit = CreateStructure("Hit", new Vector3(0f, 1.6f, 5f));
            var near = CreateStructure("Near", new Vector3(1.5f, 1.6f, 5f));

            Hitscan.Fire(_eye, Vector3.forward, 50f, 10, DamageFalloff.None, null, 2f);

            Assert.That(hit.Calls.Count(), Is.EqualTo(1));
            Assert.That(near.Calls.Count(), Is.EqualTo(1));
            Assert.That(near.Calls[0].Damage, Is.LessThan(10));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void HitscanRejectsAnInvalidExplosionRadiusEvenOnAMiss(float explosionRadius)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(
                () => Hitscan.Fire(_eye, Vector3.back, 50f, 10, DamageFalloff.None, null, explosionRadius));
            Assert.That(e.ParamName, Is.EqualTo("explosionRadius"));
        }

        private StructureHitRecorder CreateStructure(string name, Vector3 position)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _created.Add(cube);
            cube.name = name;
            cube.transform.position = position;
            Physics.SyncTransforms();
            return cube.AddComponent<StructureHitRecorder>();
        }
    }
}

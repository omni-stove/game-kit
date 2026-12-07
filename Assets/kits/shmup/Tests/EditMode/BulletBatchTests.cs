using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shmup.Tests
{
    public sealed class BulletBatchTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<BulletBatch> _batches = new List<BulletBatch>();

        [TearDown]
        public void TearDown()
        {
            foreach (var batch in _batches)
            {
                batch.Dispose();
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _batches.Clear();
            _made.Clear();
        }

        [Test]
        public void BulletsAreGroupedByTheirVisualId()
        {
            var pool = Pool();
            pool.Spawn(new System.Numerics.Vector2(10f, 20f), 270f, 100f, 0f, 0f, 4f, "bullet.round");
            pool.Spawn(new System.Numerics.Vector2(30f, 40f), 270f, 100f, 0f, 0f, 4f, "bullet.round");
            pool.Spawn(new System.Numerics.Vector2(50f, 60f), 90f, 100f, 0f, 0f, 3f, "bullet.needle");
            var batch = Batch(new Look());

            batch.Collect(pool);

            Assert.That(batch.Count, Is.EqualTo(3));
            Assert.That(batch.GroupCount, Is.EqualTo(2));
            Assert.That(batch.CountOf("bullet.round"), Is.EqualTo(2));
            Assert.That(batch.CountOf("bullet.needle"), Is.EqualTo(1));
            Assert.That(batch.CountOf("bullet.none"), Is.EqualTo(0));
        }

        [Test]
        public void EachBulletIsPlacedAtItsPositionAndDiameterFacingItsHeading()
        {
            var pool = Pool();
            pool.Spawn(new System.Numerics.Vector2(10f, 20f), 0f, 100f, 0f, 0f, 4f, "bullet.round");
            var batch = Batch(new Look());

            batch.Collect(pool);

            var placement = batch.PlacementOf("bullet.round", 0);
            Assert.That(placement.GetColumn(3), Is.EqualTo(new Vector4(10f, 20f, batch.Depth, 1f)));
            var forward = placement.MultiplyVector(Vector3.up);
            Assert.That(forward.x, Is.EqualTo(8f).Within(1e-4f), "+Y of the shape points along the heading (0 degrees is +X), one diameter long");
            Assert.That(forward.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void ClearingKeepsTheGroupsButEmptiesThem()
        {
            var pool = Pool();
            pool.Spawn(System.Numerics.Vector2.One, 0f, 1f, 0f, 0f, 1f, "bullet.round");
            var batch = Batch(new Look());
            batch.Collect(pool);

            batch.Clear();

            Assert.That(batch.Count, Is.EqualTo(0));
            Assert.That(batch.CountOf("bullet.round"), Is.EqualTo(0));
            Assert.That(batch.GroupCount, Is.EqualTo(1));
        }

        [Test]
        public void MoreBulletsThanOneDrawCanTakeAreAllCollected()
        {
            var pool = new BulletPool(BulletBatch.MaxPerDraw * 3, Area());
            for (var i = 0; i < pool.Capacity; i++)
            {
                pool.Spawn(new System.Numerics.Vector2(i % 100, i / 100f), 0f, 1f, 0f, 0f, 1f, "bullet.round");
            }

            var batch = Batch(new Look());

            batch.Collect(pool);

            Assert.That(batch.CountOf("bullet.round"), Is.EqualTo(BulletBatch.MaxPerDraw * 3));
            var last = batch.PlacementOf("bullet.round", pool.Count - 1).GetColumn(3);
            Assert.That(new Vector2(last.x, last.y), Is.EqualTo(new Vector2((pool.Count - 1) % 100, (pool.Count - 1) / 100f)));
            Assert.DoesNotThrow(() => batch.Draw(0, new Bounds(Vector3.zero, Vector3.one * 1000f)));
        }

        [Test]
        public void WithNothingSetTheBulletsAreTheStandInCircle()
        {
            var batch = Batch(new Look());

            Assert.That(batch.IsStandIn("bullet.round"), Is.True);
            Assert.That(batch.MeshOf("bullet.round"), Is.SameAs(StandInShapes.Circle()));
            Assert.That(batch.MaterialOf("bullet.round").enableInstancing, Is.True);
        }

        [Test]
        public void ASetPrefabGivesItsMeshAndAnInstancedCopyOfItsMaterial()
        {
            var mesh = new Mesh { name = "CustomNeedle" };
            _made.Add(mesh);
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomNeedleMaterial", enableInstancing = false };
            _made.Add(material);
            var prefab = new GameObject("CustomNeedle");
            _made.Add(prefab);
            var child = new GameObject("Mesh");
            child.transform.SetParent(prefab.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = material;
            var batch = Batch(new Look(new[] { new LookEntry<GameObject>("bullet.needle", prefab) }));

            Assert.That(batch.IsStandIn("bullet.needle"), Is.False);
            Assert.That(batch.MeshOf("bullet.needle"), Is.SameAs(mesh));
            Assert.That(batch.MaterialOf("bullet.needle"), Is.Not.SameAs(material), "the set material is not changed");
            Assert.That(batch.MaterialOf("bullet.needle").enableInstancing, Is.True);
            Assert.That(material.enableInstancing, Is.False);
            Assert.That(batch.IsStandIn("bullet.round"), Is.True, "other ids stay stand-ins");
        }

        [Test]
        public void APrefabWithoutAMeshFallsBackToTheStandInAndSaysSo()
        {
            var prefab = new GameObject("NoMesh");
            _made.Add(prefab);
            var batch = Batch(new Look(new[] { new LookEntry<GameObject>("bullet.round", prefab) }));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"^\[Shmup\] the look for 'bullet\.round' \('NoMesh'\)"));
            Assert.That(batch.IsStandIn("bullet.round"), Is.True);
        }

        [Test]
        public void CollectingNothingIsRefused()
        {
            Assert.Throws<System.ArgumentNullException>(() => Batch(new Look()).Collect(null));
        }

        private static BulletPool Pool()
        {
            return new BulletPool(16, Area());
        }

        private static PlayArea Area()
        {
            return new PlayArea(System.Numerics.Vector2.Zero, new System.Numerics.Vector2(100f, 100f));
        }

        private BulletBatch Batch(Look look)
        {
            var batch = new BulletBatch(look, Color.red, -0.3f);
            _batches.Add(batch);
            return batch;
        }
    }
}

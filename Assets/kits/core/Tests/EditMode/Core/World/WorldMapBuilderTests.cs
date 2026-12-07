using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WorldMapBuilderTests
    {
        [Test]
        public void APlacedBoxKeepsItsColliderCenterAndHalfExtentsAndIsTwiceAsBig()
        {
            var box = new PlacedBox(7, new Vector3(1f, 2f, 3f), new Vector3(0.5f, 1f, 4f));

            Assert.That(box.ColliderId, Is.EqualTo(7));
            Assert.That(box.Center, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(box.HalfExtents, Is.EqualTo(new Vector3(0.5f, 1f, 4f)));
            Assert.That(box.Size, Is.EqualTo(new Vector3(1f, 2f, 8f)));
            Assert.That(box.Min, Is.EqualTo(new Vector3(0.5f, 1f, -1f)));
            Assert.That(box.Max, Is.EqualTo(new Vector3(1.5f, 3f, 7f)));
        }

        [Test]
        public void AnEmptyPlacedBoxHasNoSize()
        {
            Assert.That(default(PlacedBox).Size, Is.EqualTo(Vector3.Zero));
            Assert.That(default(PlacedBox).ColliderId, Is.Zero);
        }

        [Test]
        public void BoxesTakeIdsInTheOrderTheyArePlaced()
        {
            var builder = new WorldMapBuilder(3);

            var floor = builder.AddBox(WorldCollider.StaticGroup, new Vector3(0f, -0.5f, 0f), new Vector3(10f, 0.5f, 10f));
            var door = builder.AddBox(2, new Vector3(0f, 1f, 5f), new Vector3(1f, 1f, 0.25f));
            var map = builder.Build();

            Assert.That(floor.ColliderId, Is.EqualTo(0));
            Assert.That(door.ColliderId, Is.EqualTo(1));
            Assert.That(builder.Count, Is.EqualTo(2));
            Assert.That(map.Colliders, Has.Count.EqualTo(2));

            var collider = map.Colliders[1];
            Assert.That(collider.Id, Is.EqualTo(door.ColliderId));
            Assert.That(collider.Kind, Is.EqualTo(WorldShapeKind.Box));
            Assert.That(collider.Layer, Is.EqualTo(3));
            Assert.That(collider.Group, Is.EqualTo(2));
            Assert.That(collider.Center, Is.EqualTo(door.Center));
            Assert.That(collider.HalfExtents, Is.EqualTo(door.HalfExtents));
            Assert.That(collider.Rotation, Is.EqualTo(Quaternion.Identity));
            Assert.That(map.Colliders[0].Group, Is.EqualTo(WorldCollider.StaticGroup));
        }

        [Test]
        public void ABoxFromAnAabbKeepsItsCenterAndHalfSize()
        {
            var builder = new WorldMapBuilder(0);

            var placed = builder.AddBox(WorldCollider.StaticGroup, new Aabb3(new Vector3(-1f, 0f, 2f), new Vector3(3f, 2f, 4f)));

            Assert.That(placed.Center, Is.EqualTo(new Vector3(1f, 1f, 3f)));
            Assert.That(placed.HalfExtents, Is.EqualTo(new Vector3(2f, 1f, 1f)));
            Assert.That(builder.Build().Colliders[0].Center, Is.EqualTo(placed.Center));
        }

        [Test]
        public void BoxesAddedAfterBuildingAreNotInTheEarlierMap()
        {
            var builder = new WorldMapBuilder(0);
            builder.AddBox(WorldCollider.StaticGroup, Vector3.Zero, Vector3.One);

            var first = builder.Build();
            builder.AddBox(WorldCollider.StaticGroup, new Vector3(5f, 0f, 0f), Vector3.One);

            Assert.That(first.Colliders, Has.Count.EqualTo(1));
            Assert.That(builder.Build().Colliders, Has.Count.EqualTo(2));
        }

        [Test]
        public void AnEmptyBuilderBuildsAnEmptyMap()
        {
            Assert.That(new WorldMapBuilder(0).Build().Colliders, Is.Empty);
        }

        [TestCase(-1)]
        [TestCase(32)]
        public void ALayerOutsideZeroToThirtyOneIsRefused(int layer)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new WorldMapBuilder(layer));
        }

        [Test]
        public void ABadBoxIsRefusedAndNotKept()
        {
            var builder = new WorldMapBuilder(0);

            Assert.Throws<ArgumentOutOfRangeException>(() => builder.AddBox(WorldCollider.StaticGroup, new Vector3(float.NaN, 0f, 0f), Vector3.One));
            Assert.Throws<ArgumentOutOfRangeException>(() => builder.AddBox(WorldCollider.StaticGroup, Vector3.Zero, new Vector3(-1f, 1f, 1f)));

            Assert.That(builder.Count, Is.Zero);
            Assert.That(builder.AddBox(WorldCollider.StaticGroup, Vector3.Zero, Vector3.One).ColliderId, Is.Zero);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using static TopDown.Core.Tests.TestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ArenaTests
    {
        [Test]
        public void EachRoomHasAFloorAndTwoSideWallsAndEachGapBetweenRoomsADoor()
        {
            var arena = new Arena(LayoutSpec.Default);

            Assert.That(arena.Floors, Has.Count.EqualTo(3));
            Assert.That(arena.Walls, Has.Count.EqualTo((3 * 2) + 2 + (2 * 2)), "side walls, the two end walls and two pieces around each door");
            Assert.That(arena.Doors, Has.Count.EqualTo(2));
            Assert.That(arena.Map.Colliders.Count, Is.EqualTo(3 + 12 + 2));

            var ids = new HashSet<int>();
            foreach (var collider in arena.Map.Colliders)
            {
                Assert.That(ids.Add(collider.Id), Is.True);
            }
        }

        [Test]
        public void RoomsFollowOneAnotherAlongZFromTheOrigin()
        {
            var layout = LayoutSpec.Default;

            Assert.That(layout.RoomStart(0), Is.EqualTo(0f));
            Assert.That(layout.RoomEnd(0), Is.EqualTo(14f));
            Assert.That(layout.RoomStart(1), Is.EqualTo(14f));
            Assert.That(layout.RoomEnd(2), Is.EqualTo(44f));
            Assert.That(layout.TotalLength, Is.EqualTo(44f));
            Assert.That(layout.RoomCenter(1), Is.EqualTo(new Vector2(0f, 22f)));
            Assert.That(layout.PlayerSpawnWorld, Is.EqualTo(new Vector2(0f, 2f)));
            Assert.That(layout.EnemyCount, Is.EqualTo(9));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.RoomStart(3));
        }

        [Test]
        public void RoomAtTakesTheBoundaryAsTheFartherRoom()
        {
            var layout = LayoutSpec.Default;

            Assert.That(layout.RoomAt(-0.1f), Is.EqualTo(-1));
            Assert.That(layout.RoomAt(0f), Is.EqualTo(0));
            Assert.That(layout.RoomAt(13.9f), Is.EqualTo(0));
            Assert.That(layout.RoomAt(14f), Is.EqualTo(1));
            Assert.That(layout.RoomAt(43.9f), Is.EqualTo(2));
            Assert.That(layout.RoomAt(44f), Is.EqualTo(-1));
            Assert.That(layout.RoomAt(float.NaN), Is.EqualTo(-1));
        }

        [Test]
        public void TheDoorSitsInTheMiddleOfTheWallBetweenTwoRooms()
        {
            var arena = new Arena(LayoutSpec.Default);
            var door = arena.Doors[0];

            Assert.That(door.Center, Is.EqualTo(new Vector3(0f, LayoutSpec.DefaultWallHeight * 0.5f, 14f)));
            Assert.That(door.HalfExtents.X, Is.EqualTo(LayoutSpec.DefaultDoorWidth * 0.5f));
            Assert.That(Arena.DoorGroup(0), Is.EqualTo(Arena.FirstDoorGroup));
            Assert.That(Arena.DoorGroup(1), Is.EqualTo(Arena.FirstDoorGroup + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Arena.DoorGroup(-1));
        }

        [Test]
        public void TheFloorTopIsAtZero()
        {
            var arena = new Arena(LayoutSpec.Default);

            foreach (var floor in arena.Floors)
            {
                Assert.That(floor.Center.Y + floor.HalfExtents.Y, Is.EqualTo(0f).Within(1e-6f));
            }
        }

        [Test]
        public void TheLayoutRefusesWhatCannotBePlayed()
        {
            Assert.Throws<ArgumentException>(() => new LayoutSpec(Array.Empty<RoomSpec>()));
            Assert.Throws<ArgumentException>(() => new LayoutSpec(new[] { Room("same"), Room("same") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LayoutSpec(new[] { Room("a") }, doorWidth: RoomWidth));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LayoutSpec(new[] { Room("a") }, new Vector2(0f, RoomLength)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoomSpec("a", 4f, 4f, new[] { At(DummyKind, 2f, 0f) }), "an enemy on the edge");
            Assert.Throws<ArgumentException>(() => new RoomEnemy(" ", Vector2.Zero));
        }

        [Test]
        public void ABodyHasRoomOnlyWhereItStaysClearOfHalfTheWallThickness()
        {
            var layout = new LayoutSpec(new[] { Room("a"), Room("b") }, Spawn);
            const float radius = 0.45f;

            Assert.That(layout.HasRoomFor(0, new Vector2(6.29f, 0f), radius), Is.True);
            Assert.That(layout.HasRoomFor(0, new Vector2(-6.29f, 6.29f), radius), Is.True);
            Assert.That(layout.HasRoomFor(0, new Vector2(6.31f, 0f), radius), Is.False, "against a side wall");
            Assert.That(layout.HasRoomFor(1, new Vector2(0f, -6.31f), radius), Is.False, "against the wall shared with the room before");
            Assert.That(layout.HasRoomFor(0, new Vector2(6.8f, 0f), 0f), Is.False, "half the wall thickness is kept even for a point");
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.HasRoomFor(2, Vector2.Zero, radius));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.HasRoomFor(0, Vector2.Zero, -1f));
        }
    }
}

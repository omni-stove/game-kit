using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using static TopDown.Core.Tests.TopDownTestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownArenaTests
    {
        [Test]
        public void EachRoomHasAFloorAndTwoSideWallsAndEachGapBetweenRoomsADoor()
        {
            var arena = new TopDownArena(TopDownLayoutSpec.Default);

            Assert.That(arena.Floors, Has.Count.EqualTo(3));
            Assert.That(arena.Walls, Has.Count.EqualTo((3 * 2) + 2 + (2 * 2)), "side walls, the two end walls and two pieces around each door");
            Assert.That(arena.Doors, Has.Count.EqualTo(2));
            Assert.That(arena.Map.Colliders, Has.Count.EqualTo(3 + 12 + 2));

            var ids = new HashSet<int>();
            foreach (var collider in arena.Map.Colliders)
            {
                Assert.That(ids.Add(collider.Id), Is.True);
            }
        }

        [Test]
        public void RoomsFollowOneAnotherAlongZFromTheOrigin()
        {
            var layout = TopDownLayoutSpec.Default;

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
            var layout = TopDownLayoutSpec.Default;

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
            var arena = new TopDownArena(TopDownLayoutSpec.Default);
            var door = arena.Doors[0];

            Assert.That(door.Center, Is.EqualTo(new Vector3(0f, TopDownLayoutSpec.DefaultWallHeight * 0.5f, 14f)));
            Assert.That(door.HalfExtents.X, Is.EqualTo(TopDownLayoutSpec.DefaultDoorWidth * 0.5f));
            Assert.That(TopDownArena.DoorGroup(0), Is.EqualTo(TopDownArena.FirstDoorGroup));
            Assert.That(TopDownArena.DoorGroup(1), Is.EqualTo(TopDownArena.FirstDoorGroup + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => TopDownArena.DoorGroup(-1));
        }

        [Test]
        public void TheFloorTopIsAtZero()
        {
            var arena = new TopDownArena(TopDownLayoutSpec.Default);

            foreach (var floor in arena.Floors)
            {
                Assert.That(floor.Center.Y + floor.HalfExtents.Y, Is.EqualTo(0f).Within(1e-6f));
            }
        }

        [Test]
        public void TheLayoutRefusesWhatCannotBePlayed()
        {
            Assert.Throws<ArgumentException>(() => new TopDownLayoutSpec(Array.Empty<TopDownRoomSpec>()));
            Assert.Throws<ArgumentException>(() => new TopDownLayoutSpec(new[] { Room("same"), Room("same") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TopDownLayoutSpec(new[] { Room("a") }, doorWidth: RoomWidth));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TopDownLayoutSpec(new[] { Room("a") }, new Vector2(0f, RoomLength)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TopDownRoomSpec("a", 4f, 4f, new[] { At(DummyKind, 2f, 0f) }), "an enemy on the edge");
            Assert.Throws<ArgumentException>(() => new TopDownRoomEnemy(" ", Vector2.Zero));
        }
    }
}

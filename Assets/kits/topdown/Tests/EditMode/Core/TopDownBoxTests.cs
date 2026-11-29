using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownBoxTests
    {
        [Test]
        public void ABoxKeepsItsColliderCenterAndHalfExtentsAndIsTwiceAsBig()
        {
            var box = new TopDownBox(7, new Vector3(1f, 2f, 3f), new Vector3(0.5f, 1f, 4f));

            Assert.That(box.ColliderId, Is.EqualTo(7));
            Assert.That(box.Center, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(box.HalfExtents, Is.EqualTo(new Vector3(0.5f, 1f, 4f)));
            Assert.That(box.Size, Is.EqualTo(new Vector3(1f, 2f, 8f)));
        }

        [Test]
        public void AnEmptyBoxHasNoSize()
        {
            Assert.That(default(TopDownBox).Size, Is.EqualTo(Vector3.Zero));
            Assert.That(default(TopDownBox).ColliderId, Is.Zero);
            Assert.That(new TopDownBox(0, Vector3.Zero, Vector3.Zero).Size, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void TheArenaBoxesTakeTheirSizesFromTheRoomFile()
        {
            var layout = TopDownLayoutJson.Parse(
                "{ \"doorWidth\": 3, \"wallHeight\": 3, \"wallThickness\": 0.8, \"floorThickness\": 0.25, \"playerSpawn\": [0, 0], "
                + "\"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 }, { \"id\": \"b\", \"width\": 12, \"length\": 6 } ] }",
                "rooms.json");

            var arena = new TopDownArena(layout);

            Assert.That(arena.Floors[0].Size, Is.EqualTo(new Vector3(10f, 0.25f, 8f)));
            Assert.That(arena.Floors[0].Center.Y, Is.EqualTo(-0.125f), "the top of the floor is at 0");
            Assert.That(arena.Floors[1].Size, Is.EqualTo(new Vector3(12f, 0.25f, 6f)));
            Assert.That(arena.Walls[0].Size, Is.EqualTo(new Vector3(0.8f, 3f, 8f)));
            Assert.That(arena.Walls[0].Center.X, Is.EqualTo(-5.4f).Within(1e-5f), "the side wall stands just outside the room");
            Assert.That(arena.Doors[0].Size, Is.EqualTo(new Vector3(3f, 3f, 0.8f)));
            Assert.That(arena.Doors[0].Center, Is.EqualTo(new Vector3(0f, 1.5f, 8f)));
        }

        [Test]
        public void EveryArenaBoxHasItsOwnCollider()
        {
            var arena = new TopDownArena(TopDownLayoutSpec.Default);
            var ids = new HashSet<int>();
            var count = 0;
            foreach (var boxes in new[] { arena.Floors, arena.Walls, arena.Doors })
            {
                foreach (var box in boxes)
                {
                    Assert.That(ids.Add(box.ColliderId), Is.True, "collider " + box.ColliderId + " is used twice");
                    count++;
                }
            }

            Assert.That(ids, Has.Count.EqualTo(count));
            Assert.That(ids.Contains(0), Is.True);
            Assert.That(ids.Contains(count - 1), Is.True, "ids run from 0 without gaps");
        }

        [Test]
        public void ARoomFileThatDoesNotReadLeavesTheDefaultBoxes()
        {
            var problems = new List<string>();

            var content = TopDownContentJson.Read(
                new TopDownSource("{}", "tuning.json"),
                new TopDownSource("{}", "stamina.json"),
                new TopDownSource("{}", "enemies.json"),
                new TopDownSource("{}", "behaviors.json"),
                new TopDownSource("{ \"wallThickness\": 0 }", "rooms.json"),
                problems);
            var arena = new TopDownGame(content).Arena;

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("wallThickness"));
            Assert.That(arena.Walls[0].Size.X, Is.EqualTo(TopDownLayoutSpec.DefaultWallThickness));
            Assert.That(arena.Floors[0].Size.Y, Is.EqualTo(TopDownLayoutSpec.DefaultFloorThickness));
        }
    }
}

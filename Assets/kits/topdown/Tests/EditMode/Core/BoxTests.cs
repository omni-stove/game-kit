using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BoxTests
    {
        [Test]
        public void TheArenaBoxesTakeTheirSizesFromTheRoomFile()
        {
            var layout = LayoutJson.Parse(
                "{ \"doorWidth\": 3, \"wallHeight\": 3, \"wallThickness\": 0.8, \"floorThickness\": 0.25, \"playerSpawn\": [0, 0], "
                + "\"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 }, { \"id\": \"b\", \"width\": 12, \"length\": 6 } ] }",
                "rooms.json");

            var arena = new Arena(layout);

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
            var arena = new Arena(LayoutSpec.Default);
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

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning.json"),
                new ContentSource("{}", "stamina.json"),
                new ContentSource("{}", "enemies.json"),
                new ContentSource("{}", "behaviors.json"),
                new ContentSource("{ \"wallThickness\": 0 }", "rooms.json"),
                problems);
            var arena = new Game(content).Arena;

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("wallThickness"));
            Assert.That(arena.Walls[0].Size.X, Is.EqualTo(LayoutSpec.DefaultWallThickness));
            Assert.That(arena.Floors[0].Size.Y, Is.EqualTo(LayoutSpec.DefaultFloorThickness));
        }
    }
}

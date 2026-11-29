using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownLayoutJsonTests
    {
        private const string _source = "rooms.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var layout = TopDownLayoutJson.Parse(
                "{ \"playerSpawn\": [-1.5, 2], \"doorWidth\": 3.5, \"wallHeight\": 3, \"wallThickness\": 0.8, \"floorThickness\": 0.25, "
                + "\"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [2, 1] }, { \"kind\": \"stalker\", \"position\": [-3, -2.5] } ] }, "
                + "{ \"id\": \"b\", \"width\": 12, \"length\": 6, \"enemies\": [] } ] }",
                _source);

            Assert.That(layout.PlayerSpawn, Is.EqualTo(new Vector2(-1.5f, 2f)));
            Assert.That(layout.DoorWidth, Is.EqualTo(3.5f));
            Assert.That(layout.WallHeight, Is.EqualTo(3f));
            Assert.That(layout.WallThickness, Is.EqualTo(0.8f));
            Assert.That(layout.FloorThickness, Is.EqualTo(0.25f));
            Assert.That(layout.Rooms, Has.Count.EqualTo(2));
            Assert.That(layout.Rooms[0].Width, Is.EqualTo(10f));
            Assert.That(layout.Rooms[0].Length, Is.EqualTo(8f));
            Assert.That(layout.Rooms[0].Enemies[1].Kind, Is.EqualTo("stalker"));
            Assert.That(layout.Rooms[0].Enemies[1].Position, Is.EqualTo(new Vector2(-3f, -2.5f)));
            Assert.That(layout.Rooms[1].Id, Is.EqualTo("b"));
            Assert.That(layout.Rooms[1].Enemies, Is.Empty);
            Assert.That(layout.EnemyCount, Is.EqualTo(2));
            Assert.That(layout.TotalLength, Is.EqualTo(14f));
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var layout = TopDownLayoutJson.Parse("{ \"rooms\": [ { \"id\": \"a\", \"width\": 14, \"length\": 14 } ] }", _source);

            Assert.That(layout.PlayerSpawn, Is.EqualTo(TopDownLayoutSpec.DefaultPlayerSpawn));
            Assert.That(layout.DoorWidth, Is.EqualTo(TopDownLayoutSpec.DefaultDoorWidth));
            Assert.That(layout.WallHeight, Is.EqualTo(TopDownLayoutSpec.DefaultWallHeight));
            Assert.That(layout.WallThickness, Is.EqualTo(TopDownLayoutSpec.DefaultWallThickness));
            Assert.That(layout.FloorThickness, Is.EqualTo(TopDownLayoutSpec.DefaultFloorThickness));
            Assert.That(layout.Rooms[0].Enemies, Is.Empty, "a room without enemies is empty");

            var empty = TopDownLayoutJson.Parse("{}", _source);
            Assert.That(empty.Rooms, Is.EqualTo(TopDownLayoutSpec.DefaultRooms));
        }

        [Test]
        public void TheEdgesInsideTheRoomsAreAccepted()
        {
            var layout = TopDownLayoutJson.Parse(
                "{ \"doorWidth\": 9.99, \"playerSpawn\": [4.99, -3.99], "
                + "\"rooms\": [ { \"id\": \" a \", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [-4.99, 3.99] } ] } ] }",
                _source);

            Assert.That(layout.DoorWidth, Is.EqualTo(9.99f));
            Assert.That(layout.PlayerSpawn, Is.EqualTo(new Vector2(4.99f, -3.99f)));
            Assert.That(layout.Rooms[0].Id, Is.EqualTo("a"), "ids are trimmed");
            Assert.That(layout.Rooms[0].Enemies[0].Position, Is.EqualTo(new Vector2(-4.99f, 3.99f)));
        }

        [TestCase("{ \"doorWidth\": 10, \"playerSpawn\": [0, 0], \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 } ] }", "doorWidth")]
        [TestCase("{ \"doorWidth\": 0, \"playerSpawn\": [0, 0], \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 } ] }", "doorWidth")]
        [TestCase("{ \"playerSpawn\": [5, 0], \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 } ] }", "playerSpawn")]
        [TestCase("{ \"playerSpawn\": [0, -4], \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 } ] }", "playerSpawn")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [0, 4] } ] } ] }", "rooms[0].enemies")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 0, \"length\": 8 } ] }", "rooms[0].width")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": -1 } ] }", "rooms[0].length")]
        [TestCase("{ \"wallHeight\": 0 }", "wallHeight")]
        [TestCase("{ \"wallThickness\": 0 }", "wallThickness")]
        [TestCase("{ \"floorThickness\": -0.5 }", "floorThickness")]
        public void ValuesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TopDownLayoutJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8 }, { \"id\": \"a\", \"width\": 10, \"length\": 8 } ] }", "rooms")]
        [TestCase("{ \"rooms\": { \"id\": \"a\" } }", "rooms")]
        [TestCase("{ \"rooms\": [ 5 ] }", "rooms[0]")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": \"wide\", \"length\": 8 } ] }", "rooms[0].width")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10 } ] }", "rooms[0].length")]
        [TestCase("{ \"rooms\": [ { \"id\": 3, \"width\": 10, \"length\": 8 } ] }", "rooms[0].id")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"height\": 3 } ] }", "rooms[0].height")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"position\": [0, 0] } ] } ] }", "rooms[0].enemies[0].kind")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\" } ] } ] }", "rooms[0].enemies[0].position")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": null } ] } ] }", "rooms[0].enemies[0].position")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [\"x\", 0] } ] } ] }", "rooms[0].enemies[0].position[0]")]
        [TestCase("{ \"playerSpawn\": { \"x\": 0, \"z\": 0 } }", "playerSpawn")]
        [TestCase("{ \"doorWidth\": \"wide\" }", "doorWidth")]
        [TestCase("{ \"door\": 2 }", "door")]
        [TestCase("{ \"rooms\": [", null)]
        [TestCase("[]", null)]
        public void JsonThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TopDownLayoutJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }
    }
}

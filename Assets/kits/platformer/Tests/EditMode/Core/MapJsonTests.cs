using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class MapJsonTests
    {
        private const string _twoRooms = @"{
  ""tileSize"": 2,
  ""startRoom"": ""a"",
  ""start"": [1, 1],
  ""goal"": ""b"",
  ""rooms"": [
    {
      ""id"": ""a"",
      ""nameKey"": ""room.a"",
      ""tiles"": [""####"", ""#..."", ""#..."", ""####""],
      ""exits"": [{ ""id"": ""east"", ""side"": ""Right"", ""start"": 1, ""length"": 2, ""to"": ""b"", ""toExit"": ""west"" }],
      ""pickups"": [{ ""id"": ""orb"", ""ability"": ""dash"", ""at"": [2, 1] }],
      ""savePoints"": [{ ""id"": ""save"", ""at"": [1, 2] }],
      ""enemies"": [{ ""kind"": ""walker"", ""at"": [2, 2] }]
    },
    {
      ""id"": ""b"",
      ""tiles"": [""####"", ""...#"", ""...#"", ""####""],
      ""exits"": [{ ""id"": ""west"", ""side"": ""Left"", ""start"": 1, ""length"": 2, ""to"": ""a"", ""toExit"": ""east"" }]
    }
  ]
}";

        [Test]
        public void EveryItemIsRead()
        {
            var map = MapJson.Parse(_twoRooms, "rooms.json");

            Assert.That(map.TileSize, Is.EqualTo(2f));
            Assert.That(map.StartRoom, Is.EqualTo("a"));
            Assert.That(map.Start, Is.EqualTo(new Spot(1, 1)));
            Assert.That(map.Goal, Is.EqualTo("b"));
            var a = map.Find("a");
            Assert.That(a.NameKey, Is.EqualTo("room.a"));
            Assert.That(a.Columns, Is.EqualTo(4));
            Assert.That(a.Exits[0].Side, Is.EqualTo(ExitSide.Right));
            Assert.That(a.Exits[0].Start, Is.EqualTo(1));
            Assert.That(a.Exits[0].Length, Is.EqualTo(2));
            Assert.That(a.Exits[0].To, Is.EqualTo("b"));
            Assert.That(a.Exits[0].ToExit, Is.EqualTo("west"));
            Assert.That(a.Pickups[0].Ability, Is.EqualTo("dash"));
            Assert.That(a.Pickups[0].At, Is.EqualTo(new Spot(2, 1)));
            Assert.That(a.SavePoints[0].At, Is.EqualTo(new Spot(1, 2)));
            Assert.That(a.Enemies[0].Kind, Is.EqualTo("walker"));
            Assert.That(map.Find("b").Pickups, Is.Empty);
        }

        [Test]
        public void WithoutRoomsTheDefaultMapIsUsed()
        {
            Assert.That(MapJson.Parse("{}", "rooms.json"), Is.SameAs(MapSpec.Default));
        }

        [Test]
        public void AnOpenEdgeIsReportedAtTheRoomTiles()
        {
            var text = _twoRooms.Replace(@"""####"", ""#..."", ""#..."", ""####""", @"""####"", ""#..."", ""#..."", ""#...""");

            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse(text, "rooms.json"));

            Assert.That(e.Item, Is.EqualTo("rooms[0].tiles"));
        }

        [Test]
        public void AnUnknownSideIsRefused()
        {
            var text = _twoRooms.Replace(@"""side"": ""Right""", @"""side"": ""East""");

            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse(text, "rooms.json"));

            Assert.That(e.Item, Is.EqualTo("rooms[0].exits[0].side"));
        }

        [Test]
        public void ASpotMustBeTwoWholeNumbersFromZero()
        {
            Assert.That(
                Assert.Throws<TuningJsonException>(() => MapJson.Parse(_twoRooms.Replace(@"""start"": [1, 1]", @"""start"": [1]"), "rooms.json")).Item,
                Is.EqualTo("start"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => MapJson.Parse(_twoRooms.Replace(@"""at"": [2, 1]", @"""at"": [2, -1]"), "rooms.json")).Item,
                Is.EqualTo("rooms[0].pickups[0].at"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => MapJson.Parse(_twoRooms.Replace(@"""at"": [2, 1]", @"""at"": [2, 1.5]"), "rooms.json")).Item,
                Is.EqualTo("rooms[0].pickups[0].at[1]"));
        }

        [Test]
        public void ALinkToAMissingRoomIsReportedAtTheRooms()
        {
            var text = _twoRooms.Replace(@"""to"": ""b""", @"""to"": ""c""");

            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse(text, "rooms.json"));

            Assert.That(e.Item, Is.EqualTo("rooms"));
            Assert.That(e.Message, Does.Contain("'c'"));
        }

        [Test]
        public void MissingRequiredItemsAreRefused()
        {
            Assert.That(
                Assert.Throws<TuningJsonException>(() => MapJson.Parse(_twoRooms.Replace(@"""goal"": ""b"",", string.Empty), "rooms.json")).Item,
                Is.EqualTo("goal"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => MapJson.Parse(_twoRooms.Replace(@"""length"": 2, ""to"": ""b""", @"""to"": ""b"""), "rooms.json")).Item,
                Is.EqualTo("rooms[0].exits[0].length"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => MapJson.Parse(@"{ ""startRoom"": ""a"", ""start"": [0, 0], ""goal"": ""b"", ""rooms"": [{ ""id"": ""a"" }] }", "rooms.json")).Item,
                Is.EqualTo("rooms[0].tiles"));
        }

        [Test]
        public void UnknownItemsAreRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse(_twoRooms.Replace(@"""nameKey"": ""room.a"",", @"""name"": ""A"","), "rooms.json"));

            Assert.That(e.Item, Is.EqualTo("rooms[0].name"));
        }
    }
}

using System;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TerrainJsonTests
    {
        private const string _source = "terrain.json";

        [Test]
        public void EachEntryBecomesOneTerrainInTheOrderWritten()
        {
            var catalog = TerrainJson.Parse(
                "{ \"terrain\": [ { \"id\": \"road\", \"moveCost\": 1, \"defense\": 0, \"visualId\": \"terrain.road\" }, { \"id\": \"hill\", \"moveCost\": 2, \"defense\": 3 } ] }",
                _source);

            Assert.That(catalog.Terrain, Has.Count.EqualTo(2));
            Assert.That(catalog.Terrain[0].Id, Is.EqualTo("road"));
            Assert.That(catalog.Terrain[0].VisualId, Is.EqualTo("terrain.road"));
            Assert.That(catalog.Terrain[1].Id, Is.EqualTo("hill"));
            Assert.That(catalog.Terrain[1].MoveCost, Is.EqualTo(2));
            Assert.That(catalog.Terrain[1].Defense, Is.EqualTo(3));
        }

        [Test]
        public void TheBoundaryValuesOfATerrainAreAccepted()
        {
            var catalog = TerrainJson.Parse(
                "{ \"terrain\": [ { \"id\": \" bog \", \"moveCost\": 1, \"defense\": -5, \"visualId\": \"  \" }, { \"id\": \"peak\", \"moveCost\": 2147483647, \"passable\": true } ] }",
                _source);

            var bog = catalog.Find("bog");
            Assert.That(bog.MoveCost, Is.EqualTo(1), "1 is the cheapest step");
            Assert.That(bog.Defense, Is.EqualTo(-5), "a negative defense makes ground that is harder to hold");
            Assert.That(bog.VisualId, Is.Empty, "a blank visualId means none");
            Assert.That(catalog.Find("peak").MoveCost, Is.EqualTo(int.MaxValue));
        }

        [TestCase("{ \"terrain\": [ { \"id\": \" \" } ] }", "terrain[0].id")]
        [TestCase("{ \"terrain\": [ { \"id\": 3 } ] }", "terrain[0].id")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\" }, { \"id\": \" a \" } ] }", "terrain[1].id")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"moveCost\": -1 } ] }", "terrain[0].moveCost")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"moveCost\": 2147483648 } ] }", "terrain[0].moveCost")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"visualId\": 1 } ] }", "terrain[0].visualId")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\" } ], \"extra\": 1 }", "extra")]
        public void AnEntryJustPastItsLimitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TerrainJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ARepeatedIdIsNamedInTheMessage()
        {
            var e = Assert.Throws<TuningJsonException>(() => TerrainJson.Parse("{ \"terrain\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", _source));

            Assert.That(e.Message, Does.Contain("id 'a' is used by more than one terrain"));
        }

        [TestCase("{")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\" } }")]
        [TestCase("[]")]
        public void TextThatIsNotAJsonObjectIsRefused(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => TerrainJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => TerrainJson.Parse(null, _source));
        }
    }
}

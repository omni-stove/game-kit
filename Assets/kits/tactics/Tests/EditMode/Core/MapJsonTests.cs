using System;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class MapJsonTests
    {
        private const string _source = "map.json";
        private static readonly string[] _oneCell = { "." };

        [Test]
        public void TheFileReplacesTheDefaultMapWithItsOwn()
        {
            var map = MapJson.Parse(
                "{ \"rows\": [\"..\", \"x.\", \"..\"], \"legend\": { \".\": \"road\", \"x\": \"ruin\" },"
                + " \"units\": [ { \"unitId\": \"knight\", \"team\": \"Enemy\", \"cell\": [1, 2] }, { \"unitId\": \"healer\", \"team\": \"Player\", \"cell\": [0, 0] } ] }",
                _source);

            Assert.That(map.Width, Is.EqualTo(2));
            Assert.That(map.Height, Is.EqualTo(3));
            Assert.That(map.TerrainIdAt(new Cell(0, 1)), Is.EqualTo("ruin"));
            Assert.That(map.TerrainIdAt(new Cell(1, 1)), Is.EqualTo("road"));
            Assert.That(map.Units, Has.Count.EqualTo(2));
            Assert.That(map.Units[0].UnitId, Is.EqualTo("knight"), "placements keep the written order");
            Assert.That(map.Units[0].Team, Is.EqualTo(Faction.Enemy));
            Assert.That(map.Units[0].Cell, Is.EqualTo(new Cell(1, 2)));
            Assert.That(map.Units[1].UnitId, Is.EqualTo("healer"));
        }

        [Test]
        public void OnlyTheUnitsCanBeWrittenOverTheDefaultBoard()
        {
            var map = MapJson.Parse("{ \"units\": [ { \"unitId\": \"archer\", \"team\": \"Player\", \"cell\": [11, 9] } ] }", _source);

            Assert.That(map.Rows, Is.EqualTo(MapSpec.DefaultRows));
            Assert.That(map.Units, Has.Count.EqualTo(1));
            Assert.That(map.Units[0].Cell, Is.EqualTo(new Cell(11, 9)), "the far corner of the 12x10 default board");
        }

        [Test]
        public void AOneCellBoardWithAUnitInItIsAccepted()
        {
            var map = MapJson.Parse(
                "{ \"rows\": [\".\"], \"legend\": { \".\": \" plain \" }, \"units\": [ { \"unitId\": \" scout \", \"team\": \"Player\", \"cell\": [0, 0] } ] }",
                _source);

            Assert.That(map.Rows, Is.EqualTo(_oneCell));
            Assert.That(map.Width, Is.EqualTo(1));
            Assert.That(map.Height, Is.EqualTo(1));
            Assert.That(map.Legend['.'], Is.EqualTo("plain"), "legend terrain ids are trimmed");
            Assert.That(map.Units[0].UnitId, Is.EqualTo("scout"));
        }

        [Test]
        public void ALegendWithoutRowsMustStillCoverTheDefaultRows()
        {
            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse("{ \"legend\": { \".\": \"plain\" } }", _source));

            Assert.That(e.Item, Does.StartWith("rows["), "the default rows use characters the written legend lacks");
        }

        [TestCase("{ \"rows\": [\".\"], \"legend\": {}, \"units\": [] }", "rows[0]")]
        [TestCase("{ \"rows\": \"..\" }", "rows")]
        [TestCase("{ \"rows\": [\"..\", \"...\"], \"legend\": { \".\": \"plain\" }, \"units\": [] }", "rows[1]")]
        [TestCase("{ \"legend\": { \"\": \"plain\" } }", "legend.")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [2, 0] } ] }", "units[0].cell")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [-1, 0] } ] }", "units[0].cell")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [0, 1] } ] }", "units[0].cell")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [0, 0, 0] } ] }", "units[0].cell")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": { \"x\": 0, \"y\": 0 } } ] }", "units[0].cell")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [0, \"0\"] } ] }", "units[0].cell[1]")]
        [TestCase("{ \"rows\": [\"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [ { \"unitId\": \"a\", \"team\": 0, \"cell\": [0, 0] } ] }", "units[0].team")]
        public void AnItemJustPastItsLimitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{")]
        [TestCase("{ \"rows\": [\"..\" }")]
        [TestCase("[]")]
        public void TextThatIsNotAJsonObjectIsRefused(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => MapJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => MapJson.Parse(null, _source));
        }
    }
}

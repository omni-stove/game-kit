using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MapRevealJsonTests
    {
        private const string _source = "map-reveal.json";

        private static readonly string[] _expectedItemNames = { "cellSize", "revealRadius", "originX", "originZ", "columns", "rows" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = MapRevealJson.Parse(
                "{\"cellSize\": 8, \"revealRadius\": 24.5, \"originX\": -256, \"originZ\": 0, \"columns\": 64, \"rows\": 32}", _source);

            Assert.That(spec.CellSize, Is.EqualTo(8f));
            Assert.That(spec.RevealRadius, Is.EqualTo(24.5f));
            Assert.That(spec.OriginX, Is.EqualTo(-256f));
            Assert.That(spec.OriginZ, Is.EqualTo(0f));
            Assert.That(spec.Columns, Is.EqualTo(64));
            Assert.That(spec.Rows, Is.EqualTo(32));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = MapRevealJson.Parse("{\"revealRadius\": 12}", _source);

            Assert.That(spec.CellSize, Is.EqualTo(MapRevealSpec.DefaultCellSize));
            Assert.That(spec.RevealRadius, Is.EqualTo(12f));
            Assert.That(spec.OriginX, Is.EqualTo(MapRevealSpec.DefaultOriginX));
            Assert.That(spec.OriginZ, Is.EqualTo(MapRevealSpec.DefaultOriginZ));
            Assert.That(spec.Columns, Is.EqualTo(MapRevealSpec.DefaultColumns));
            Assert.That(spec.Rows, Is.EqualTo(MapRevealSpec.DefaultRows));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(MapRevealJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(MapRevealJson.ResourcePath, Is.EqualTo("Tuning/map-reveal"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"cellSize\": 0}").Item, Is.EqualTo("cellSize"));
            Assert.That(Reject("{\"revealRadius\": -1}").Item, Is.EqualTo("revealRadius"));
            Assert.That(Reject("{\"columns\": 0}").Item, Is.EqualTo("columns"));
            Assert.That(Reject("{\"columns\": 2048, \"rows\": 1024}").Item, Is.EqualTo("rows"));
            Assert.That(Reject("{\"rows\": \"ten\"}").Item, Is.EqualTo("rows"));
            Assert.That(Reject("{\"radius\": 10}").Item, Is.EqualTo("radius"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => MapRevealJson.Parse("{\"cellSize\": ", _source));
            Assert.Throws<TuningJsonException>(() => MapRevealJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => MapRevealJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => MapRevealJson.Parse(json, _source));
        }
    }
}

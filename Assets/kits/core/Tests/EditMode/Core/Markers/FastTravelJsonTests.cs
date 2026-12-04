using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FastTravelJsonTests
    {
        private const string _source = "fast-travel.json";

        private static readonly string[] _expectedItemNames = { "points", "discoverRadius" };
        private static readonly string[] _expectedPointItemNames = { "id", "position", "headingDegrees", "nameKey", "discoveredAtStart" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = FastTravelJson.Parse(
                "{\"discoverRadius\": 8, \"points\": ["
                + "{\"id\": \"village\", \"position\": [1, 2, 3], \"headingDegrees\": -45, \"nameKey\": \"travel.village\", \"discoveredAtStart\": true},"
                + " {\"id\": \"tower\", \"position\": [100, 20, -5]}]}",
                _source);

            Assert.That(spec.DiscoverRadius, Is.EqualTo(8f));
            Assert.That(spec.Points.Count, Is.EqualTo(2));
            var village = spec.Find("village");
            Assert.That(village.Position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(village.HeadingDegrees, Is.EqualTo(315f));
            Assert.That(village.NameKey, Is.EqualTo("travel.village"));
            Assert.That(village.DiscoveredAtStart, Is.True);
            var tower = spec.Find("tower");
            Assert.That(tower.Position, Is.EqualTo(new Vector3(100f, 20f, -5f)));
            Assert.That(tower.HeadingDegrees, Is.EqualTo(0f));
            Assert.That(tower.NameKey, Is.EqualTo(string.Empty));
            Assert.That(tower.DiscoveredAtStart, Is.False);
            Assert.That(spec.Find("Tower"), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = FastTravelJson.Parse("{}", _source);

            Assert.That(spec.Points, Is.Empty);
            Assert.That(spec.DiscoverRadius, Is.EqualTo(FastTravelSpec.DefaultDiscoverRadius));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(FastTravelJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(FastTravelJson.PointItemNames, Is.EqualTo(_expectedPointItemNames));
            Assert.That(FastTravelJson.ResourcePath, Is.EqualTo("Tuning/fast-travel"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"points\": [{\"position\": [0, 0, 0]}]}").Item, Is.EqualTo("points[0].id"));
            Assert.That(Reject("{\"points\": [{\"id\": \" \", \"position\": [0, 0, 0]}]}").Item, Is.EqualTo("points[0].id"));
            Assert.That(Reject("{\"points\": [{\"id\": \"a\"}]}").Item, Is.EqualTo("points[0].position"));
            Assert.That(Reject("{\"points\": [{\"id\": \"a\", \"position\": [0, 0]}]}").Item, Is.EqualTo("points[0].position"));
            Assert.That(Reject("{\"points\": [{\"id\": \"a\", \"position\": [0, 0, 0], \"headingDegrees\": \"north\"}]}").Item, Is.EqualTo("points[0].headingDegrees"));
            Assert.That(Reject("{\"points\": [{\"id\": \"a\", \"position\": [0, 0, 0], \"name\": \"Village\"}]}").Item, Is.EqualTo("points[0].name"));
            Assert.That(
                Reject("{\"points\": [{\"id\": \"a\", \"position\": [0, 0, 0]}, {\"id\": \"a\", \"position\": [1, 0, 0]}]}").Item,
                Is.EqualTo("points"));
            Assert.That(Reject("{\"discoverRadius\": -1}").Item, Is.EqualTo("discoverRadius"));
            Assert.That(Reject("{\"destinations\": []}").Item, Is.EqualTo("destinations"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => FastTravelJson.Parse("{\"points\": [", _source));
            Assert.Throws<TuningJsonException>(() => FastTravelJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => FastTravelJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => FastTravelJson.Parse(json, _source));
        }
    }
}

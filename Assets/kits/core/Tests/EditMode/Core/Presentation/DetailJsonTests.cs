using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DetailJsonTests
    {
        private const string _source = "tuning.json";
        private const string _kind = "detail test JSON";

        private static readonly string[] _outerItems = { DetailJson.Item, "other" };

        private static readonly float[] _descending = { 5f, 3f };
        private static readonly float[] _single = { 5f };
        private static readonly float[] _pair = { 10f, 20f };
        private static readonly float[] _twoLevels = { 20f, 40f };
        private static readonly float[] _kitLevels = { 15f };
        private static readonly DetailSpec _kitDefault = new DetailSpec(_kitLevels, cullDistance: 40f, hysteresis: 2f, checksPerFrame: 16);

        private static readonly string[] _itemNames = { "levels", "cullDistance", "hysteresis", "checksPerFrame" };

        [Test]
        public void TheDefaultNeverHidesAndHasOneLevel()
        {
            var spec = DetailSpec.Default;

            Assert.That(spec.LevelDistances, Is.Empty);
            Assert.That(spec.LevelCount, Is.EqualTo(1));
            Assert.That(spec.CullDistance, Is.EqualTo(DetailSpec.NoCullDistance));
            Assert.That(spec.Culls, Is.False);
            Assert.That(spec.Hysteresis, Is.EqualTo(1f));
            Assert.That(spec.ChecksPerFrame, Is.EqualTo(64));
            Assert.That(spec.ChangesWithDistance, Is.False);
        }

        [Test]
        public void ReadsEveryItem()
        {
            var spec = Parse("{\"detail\": {\"levels\": [20, 40], \"cullDistance\": 60, \"hysteresis\": 1.5, \"checksPerFrame\": 32}}");

            Assert.That(spec.LevelDistances, Is.EqualTo(_twoLevels));
            Assert.That(spec.LevelCount, Is.EqualTo(3));
            Assert.That(spec.CullDistance, Is.EqualTo(60f));
            Assert.That(spec.Culls, Is.True);
            Assert.That(spec.Hysteresis, Is.EqualTo(1.5f));
            Assert.That(spec.ChecksPerFrame, Is.EqualTo(32));
            Assert.That(spec.ChangesWithDistance, Is.True);
        }

        [Test]
        public void WithoutTheItemTheKitDefaultIsKept()
        {
            Assert.That(Parse("{\"other\": 1}"), Is.SameAs(_kitDefault));
            Assert.That(Parse("{}"), Is.SameAs(_kitDefault));
        }

        [Test]
        public void ALeftOutValueKeepsTheKitDefault()
        {
            var spec = Parse("{\"detail\": {\"cullDistance\": 25}}");

            Assert.That(spec.CullDistance, Is.EqualTo(25f));
            Assert.That(spec.LevelDistances, Is.EqualTo(_kitLevels));
            Assert.That(spec.Hysteresis, Is.EqualTo(2f));
            Assert.That(spec.ChecksPerFrame, Is.EqualTo(16));
        }

        [Test]
        public void AnEmptyLevelListLeavesOneLevelAndZeroStopsHiding()
        {
            var spec = Parse("{\"detail\": {\"levels\": [], \"cullDistance\": 0}}");

            Assert.That(spec.LevelCount, Is.EqualTo(1));
            Assert.That(spec.Culls, Is.False);
            Assert.That(spec.ChangesWithDistance, Is.False);
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var zeroLevel = Reject("{\"detail\": {\"levels\": [0]}}");
            var unordered = Reject("{\"detail\": {\"levels\": [20, 10]}}");
            var repeated = Reject("{\"detail\": {\"levels\": [10, 10]}}");
            var textLevel = Reject("{\"detail\": {\"levels\": [10, \"far\"]}}");
            var notAList = Reject("{\"detail\": {\"levels\": 10}}");
            var nearCull = Reject("{\"detail\": {\"levels\": [10, 20], \"cullDistance\": 20}}");
            var negativeCull = Reject("{\"detail\": {\"cullDistance\": -1}}");
            var negativeHysteresis = Reject("{\"detail\": {\"hysteresis\": -0.5}}");
            var zeroChecks = Reject("{\"detail\": {\"checksPerFrame\": 0}}");
            var halfChecks = Reject("{\"detail\": {\"checksPerFrame\": 1.5}}");
            var unknown = Reject("{\"detail\": {\"lodBias\": 1}}");
            var notAnObject = Reject("{\"detail\": 1}");

            Assert.That(zeroLevel.Item, Is.EqualTo("detail.levels"));
            Assert.That(zeroLevel.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(unordered.Item, Is.EqualTo("detail.levels"));
            Assert.That(repeated.Item, Is.EqualTo("detail.levels"));
            Assert.That(textLevel.Item, Is.EqualTo("detail.levels[1]"));
            Assert.That(notAList.Item, Is.EqualTo("detail.levels"));
            Assert.That(nearCull.Item, Is.EqualTo("detail.cullDistance"));
            Assert.That(negativeCull.Item, Is.EqualTo("detail.cullDistance"));
            Assert.That(negativeHysteresis.Item, Is.EqualTo("detail.hysteresis"));
            Assert.That(zeroChecks.Item, Is.EqualTo("detail.checksPerFrame"));
            Assert.That(halfChecks.Item, Is.EqualTo("detail.checksPerFrame"));
            Assert.That(unknown.Item, Is.EqualTo("detail.lodBias"));
            Assert.That(notAnObject.Item, Does.StartWith("detail"));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(DetailJson.Item, Is.EqualTo("detail"));
            Assert.That(DetailJson.ItemNames, Is.EqualTo(_itemNames));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(new[] { float.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(new[] { float.PositiveInfinity }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(_descending));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(_single, cullDistance: 4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(cullDistance: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(hysteresis: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DetailSpec(checksPerFrame: -1));
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.Read("{}", _source, _kind, _outerItems, fields => DetailJson.Read(fields, null)));
            Assert.Throws<ArgumentNullException>(() => DetailJson.Read(null, _kitDefault));
        }

        [Test]
        public void TheSpecKeepsItsOwnCopyOfTheLevels()
        {
            var levels = new[] { 10f, 20f };
            var spec = new DetailSpec(levels, cullDistance: 30f);

            levels[1] = 5f;

            Assert.That(spec.LevelDistances, Is.EqualTo(_pair));
        }

        private static DetailSpec Parse(string json)
        {
            return SpecJsonReader.Read(json, _source, _kind, _outerItems, fields => DetailJson.Read(fields, _kitDefault));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => Parse(json));
        }
    }
}

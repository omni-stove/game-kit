using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HealthBarJsonTests
    {
        private const string _source = "tuning.json";
        private const string _kind = "health bar test JSON";

        private static readonly string[] _outerItems = { HealthBarJson.Item, "other" };

        private static readonly HealthBarSpec _kitDefault = new HealthBarSpec(0.8f, 0.08f, 0.1f, 0.25f);

        [Test]
        public void TheDefaultsAreTheShippedStandInSizes()
        {
            var spec = HealthBarSpec.Default;

            Assert.That(spec.Width, Is.EqualTo(1f));
            Assert.That(spec.Height, Is.EqualTo(0.12f));
            Assert.That(spec.Depth, Is.EqualTo(0.15f));
            Assert.That(spec.Gap, Is.EqualTo(0.35f));
            Assert.That(spec.Facing, Is.EqualTo(CameraFacing.None), "kits that turn their own bars keep their look");
        }

        [Test]
        public void ReadsEveryItem()
        {
            var spec = Parse("{\"healthBar\": {\"width\": 2, \"height\": 0.3, \"depth\": 0.4, \"gap\": 0.5, \"facing\": \"YAxis\"}}");

            Assert.That(spec.Width, Is.EqualTo(2f));
            Assert.That(spec.Height, Is.EqualTo(0.3f));
            Assert.That(spec.Depth, Is.EqualTo(0.4f));
            Assert.That(spec.Gap, Is.EqualTo(0.5f));
            Assert.That(spec.Facing, Is.EqualTo(CameraFacing.YAxis));
        }

        [Test]
        public void ReadsEachFacingByItsName()
        {
            Assert.That(Parse("{\"healthBar\": {\"facing\": \"None\"}}").Facing, Is.EqualTo(CameraFacing.None));
            Assert.That(Parse("{\"healthBar\": {\"facing\": \"MatchCamera\"}}").Facing, Is.EqualTo(CameraFacing.MatchCamera));
            Assert.That(Parse("{\"healthBar\": {\"facing\": \"YAxis\"}}").Facing, Is.EqualTo(CameraFacing.YAxis));
        }

        [Test]
        public void AnUnknownFacingNameKeepsTheKitDefault()
        {
            var facingDefault = new HealthBarSpec(facing: CameraFacing.MatchCamera);

            Assert.That(Parse("{\"healthBar\": {\"facing\": \"Sideways\"}}").Facing, Is.EqualTo(CameraFacing.None));
            Assert.That(Parse("{\"healthBar\": {\"facing\": \"yaxis\"}}").Facing, Is.EqualTo(CameraFacing.None), "names are matched exactly");
            Assert.That(Parse("{\"healthBar\": {\"facing\": \"2\"}}").Facing, Is.EqualTo(CameraFacing.None), "a number written as a name is not a name");
            Assert.That(Parse("{\"healthBar\": {\"facing\": \"Sideways\"}}", facingDefault).Facing, Is.EqualTo(CameraFacing.MatchCamera));
            Assert.That(Parse("{\"healthBar\": {\"gap\": 1}}", facingDefault).Facing, Is.EqualTo(CameraFacing.MatchCamera), "left out keeps the kit default");
        }

        [Test]
        public void AFacingThatIsNotANameIsRefused()
        {
            Assert.That(Reject("{\"healthBar\": {\"facing\": 2}}").Item, Is.EqualTo("healthBar.facing"));
            Assert.That(Reject("{\"healthBar\": {\"facing\": null}}").Item, Is.EqualTo("healthBar.facing"));
        }

        [Test]
        public void WithoutTheItemTheKitDefaultIsKept()
        {
            Assert.That(Parse("{\"other\": 1}"), Is.SameAs(_kitDefault));
            Assert.That(Parse("{}"), Is.SameAs(_kitDefault));
        }

        [Test]
        public void ALeftOutSizeKeepsTheKitDefaultNotTheCoreOne()
        {
            var spec = Parse("{\"healthBar\": {\"gap\": 1}}");

            Assert.That(spec.Gap, Is.EqualTo(1f));
            Assert.That(spec.Width, Is.EqualTo(0.8f));
            Assert.That(spec.Height, Is.EqualTo(0.08f));
            Assert.That(spec.Depth, Is.EqualTo(0.1f));
        }

        [Test]
        public void AGapOfZeroSitsTheBarOnTheHead()
        {
            Assert.That(Parse("{\"healthBar\": {\"gap\": 0}}").Gap, Is.Zero);
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var zeroWidth = Reject("{\"healthBar\": {\"width\": 0}}");
            var negativeHeight = Reject("{\"healthBar\": {\"height\": -1}}");
            var hugeDepth = Reject("{\"healthBar\": {\"depth\": 1e39}}");
            var negativeGap = Reject("{\"healthBar\": {\"gap\": -0.1}}");
            var textWidth = Reject("{\"healthBar\": {\"width\": \"wide\"}}");
            var unknown = Reject("{\"healthBar\": {\"length\": 1}}");
            var notAnObject = Reject("{\"healthBar\": 1}");

            Assert.That(zeroWidth.Item, Is.EqualTo("healthBar.width"));
            Assert.That(zeroWidth.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeHeight.Item, Is.EqualTo("healthBar.height"));
            Assert.That(hugeDepth.Item, Is.EqualTo("healthBar.depth"));
            Assert.That(negativeGap.Item, Is.EqualTo("healthBar.gap"));
            Assert.That(textWidth.Item, Is.EqualTo("healthBar.width"));
            Assert.That(unknown.Item, Is.EqualTo("healthBar.length"));
            Assert.That(notAnObject.Item, Does.StartWith("healthBar"));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(HealthBarJson.Item, Is.EqualTo("healthBar"));
            Assert.That(HealthBarJson.ItemNames, Is.EqualTo(_itemNames));
        }

        private static readonly string[] _itemNames = { "width", "height", "depth", "gap", "facing" };

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthBarSpec(width: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthBarSpec(height: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthBarSpec(depth: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthBarSpec(gap: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthBarSpec(facing: (CameraFacing)99));
            Assert.Throws<ArgumentNullException>(() => HealthBarJson.ReadFacing(null, CameraFacing.None));
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.Read("{}", _source, _kind, _outerItems, fields => HealthBarJson.Read(fields, null)));
            Assert.Throws<ArgumentNullException>(() => HealthBarJson.Read(null, _kitDefault));
        }

        [Test]
        public void TheFractionIsTheShareLeftKeptBetweenEmptyAndFull()
        {
            Assert.That(HealthBarSpec.Fraction(15, 20), Is.EqualTo(0.75f));
            Assert.That(HealthBarSpec.Fraction(25, 20), Is.EqualTo(1f));
            Assert.That(HealthBarSpec.Fraction(-5, 20), Is.Zero);
            Assert.That(HealthBarSpec.Fraction(5, 0), Is.Zero, "nothing to fill");
            Assert.That(HealthBarSpec.Fraction(0.4f), Is.EqualTo(0.4f));
            Assert.That(HealthBarSpec.Fraction(float.NaN), Is.Zero);
            Assert.That(HealthBarSpec.Fraction(float.PositiveInfinity), Is.EqualTo(1f));
        }

        private static HealthBarSpec Parse(string json)
        {
            return Parse(json, _kitDefault);
        }

        private static HealthBarSpec Parse(string json, HealthBarSpec kitDefault)
        {
            return SpecJsonReader.Read(json, _source, _kind, _outerItems, fields => HealthBarJson.Read(fields, kitDefault));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => Parse(json));
        }
    }
}

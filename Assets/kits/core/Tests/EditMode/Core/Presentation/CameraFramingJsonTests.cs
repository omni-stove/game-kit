using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFramingJsonTests
    {
        private const string _source = "camera-framing.json";

        private static readonly string[] _expectedItemNames =
        {
            "distance",
            "height",
            "fitMargin",
            "pullStep",
            "maxPullSteps",
            "targetHeight",
        };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CameraFramingJson.Parse(
                "{\"distance\": 9, \"height\": 4.5, \"fitMargin\": 0.6, \"pullStep\": 0.5, \"maxPullSteps\": 10, \"targetHeight\": 1.5}",
                _source);

            Assert.That(spec.Distance, Is.EqualTo(9f));
            Assert.That(spec.Height, Is.EqualTo(4.5f));
            Assert.That(spec.FitMargin, Is.EqualTo(0.6f));
            Assert.That(spec.PullStep, Is.EqualTo(0.5f));
            Assert.That(spec.MaxPullSteps, Is.EqualTo(10));
            Assert.That(spec.TargetHeight, Is.EqualTo(1.5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = CameraFramingJson.Parse("{}", _source);

            Assert.That(empty.Distance, Is.EqualTo(7f));
            Assert.That(empty.Height, Is.EqualTo(3f));
            Assert.That(empty.FitMargin, Is.EqualTo(0.8f));
            Assert.That(empty.PullStep, Is.EqualTo(0.25f));
            Assert.That(empty.MaxPullSteps, Is.EqualTo(64));
            Assert.That(empty.TargetHeight, Is.EqualTo(2f));

            var partial = CameraFramingJson.Parse("{\"maxPullSteps\": 3}", _source);

            Assert.That(partial.MaxPullSteps, Is.EqualTo(3));
            Assert.That(partial.Distance, Is.EqualTo(CameraFramingSpec.DefaultDistance));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CameraFramingJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CameraFramingJson.ResourcePath, Is.EqualTo("Tuning/camera-framing"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var zeroDistance = Reject("{\"distance\": 0}");
            var negativeHeight = Reject("{\"height\": -1}");
            var wideMargin = Reject("{\"fitMargin\": 1.5}");
            var negativeStep = Reject("{\"pullStep\": -0.1}");
            var negativeSteps = Reject("{\"maxPullSteps\": -1}");
            var fractionalSteps = Reject("{\"maxPullSteps\": 1.5}");
            var textHeight = Reject("{\"targetHeight\": \"tall\"}");
            var unknown = Reject("{\"margin\": 0.5}");

            Assert.That(zeroDistance.Item, Is.EqualTo("distance"));
            Assert.That(zeroDistance.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeHeight.Item, Is.EqualTo("height"));
            Assert.That(wideMargin.Item, Is.EqualTo("fitMargin"));
            Assert.That(negativeStep.Item, Is.EqualTo("pullStep"));
            Assert.That(negativeSteps.Item, Is.EqualTo("maxPullSteps"));
            Assert.That(fractionalSteps.Item, Is.EqualTo("maxPullSteps"));
            Assert.That(textHeight.Item, Is.EqualTo("targetHeight"));
            Assert.That(unknown.Item, Is.EqualTo("margin"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CameraFramingJson.Parse("{\"distance\": ", _source));
            Assert.Throws<TuningJsonException>(() => CameraFramingJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CameraFramingJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CameraFramingJson.Parse(json, _source));
        }
    }
}

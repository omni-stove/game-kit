using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LatencyCalibrationJsonTests
    {
        private const string _source = "latency-calibration.json";

        private static readonly string[] _expectedItemNames = { "minTaps", "outlierMs", "minOffsetMs", "maxOffsetMs" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = LatencyCalibrationJson.Parse("{\"minTaps\": 12, \"outlierMs\": 35.5, \"minOffsetMs\": -100, \"maxOffsetMs\": 400}", _source);

            Assert.That(spec.MinTaps, Is.EqualTo(12));
            Assert.That(spec.OutlierMs, Is.EqualTo(35.5));
            Assert.That(spec.MinOffsetMs, Is.EqualTo(-100.0));
            Assert.That(spec.MaxOffsetMs, Is.EqualTo(400.0));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = LatencyCalibrationJson.Parse("{}", _source);

            Assert.That(spec.MinTaps, Is.EqualTo(8));
            Assert.That(spec.OutlierMs, Is.EqualTo(50.0));
            Assert.That(spec.MinOffsetMs, Is.EqualTo(-300.0));
            Assert.That(spec.MaxOffsetMs, Is.EqualTo(300.0));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(LatencyCalibrationJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(LatencyCalibrationJson.ResourcePath, Is.EqualTo("Tuning/latency-calibration"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"minTaps\": 0}").Item, Is.EqualTo("minTaps"));
            Assert.That(Reject("{\"minTaps\": 2.5}").Item, Is.EqualTo("minTaps"));
            Assert.That(Reject("{\"outlierMs\": -1}").Item, Is.EqualTo("outlierMs"));
            Assert.That(Reject("{\"minOffsetMs\": -5000}").Item, Is.EqualTo("minOffsetMs"));
            Assert.That(Reject("{\"minOffsetMs\": 50, \"maxOffsetMs\": 10}").Item, Is.EqualTo("maxOffsetMs"));
            Assert.That(Reject("{\"maxOffsetMs\": \"late\"}").Item, Is.EqualTo("maxOffsetMs"));
            Assert.That(Reject("{\"offsetMs\": 10}").Item, Is.EqualTo("offsetMs"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => LatencyCalibrationJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => LatencyCalibrationJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => LatencyCalibrationJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => LatencyCalibrationJson.Parse(json, _source));
        }
    }
}

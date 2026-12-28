using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DownMeterJsonTests
    {
        private const string _source = "down.json";

        private static readonly string[] _robotFieldNames = { "name", "down" };
        private static readonly string[] _expectedItemNames = { "downMax", "decayPerSecond", "downedSeconds", "getUpInvulnerableSeconds" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = DownMeterJson.Parse(
                "{\"downMax\": 80, \"decayPerSecond\": 10.5, \"downedSeconds\": 2, \"getUpInvulnerableSeconds\": 0.5}", _source);

            Assert.That(spec.DownMax, Is.EqualTo(80f));
            Assert.That(spec.DecayPerSecond, Is.EqualTo(10.5f));
            Assert.That(spec.DownedSeconds, Is.EqualTo(2f));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = DownMeterJson.Parse("{}", _source);

            Assert.That(empty.DownMax, Is.EqualTo(100f));
            Assert.That(empty.DecayPerSecond, Is.EqualTo(25f));
            Assert.That(empty.DownedSeconds, Is.EqualTo(1.5f));
            Assert.That(empty.GetUpInvulnerableSeconds, Is.EqualTo(1f));

            var some = DownMeterJson.Parse("{\"downedSeconds\": 3}", _source);

            Assert.That(some.DownMax, Is.EqualTo(DownMeterSpec.DefaultDownMax));
            Assert.That(some.DecayPerSecond, Is.EqualTo(DownMeterSpec.DefaultDecayPerSecond));
            Assert.That(some.DownedSeconds, Is.EqualTo(3f));
            Assert.That(some.GetUpInvulnerableSeconds, Is.EqualTo(DownMeterSpec.DefaultGetUpInvulnerableSeconds));
        }

        [Test]
        public void ZeroSecondsAndZeroDecayAreAllowed()
        {
            var spec = DownMeterJson.Parse("{\"decayPerSecond\": 0, \"downedSeconds\": 0, \"getUpInvulnerableSeconds\": 0}", _source);

            Assert.That(spec.DecayPerSecond, Is.EqualTo(0f));
            Assert.That(spec.DownedSeconds, Is.EqualTo(0f));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void TheReadSpecDrivesAMeter()
        {
            var meter = new DownMeter(DownMeterJson.Parse("{\"downMax\": 50, \"downedSeconds\": 2, \"getUpInvulnerableSeconds\": 1}", _source));

            Assert.That(meter.Hit(50f), Is.EqualTo(DownHit.KnockedDown));
            meter.Tick(2f);
            Assert.That(meter.State, Is.EqualTo(DownState.GettingUp));
            meter.Tick(1f);
            Assert.That(meter.State, Is.EqualTo(DownState.Standing));
        }

        [Test]
        public void ReadsAnObjectInsideAnotherDocument()
        {
            var spec = SpecJsonReader.Read(
                "{\"name\": \"robot\", \"down\": {\"downMax\": 60}}",
                "robot.json",
                "robot JSON",
                _robotFieldNames,
                fields => DownMeterJson.Read(fields, "down"));

            Assert.That(spec.DownMax, Is.EqualTo(60f));
            Assert.That(spec.DownedSeconds, Is.EqualTo(DownMeterSpec.DefaultDownedSeconds));

            var none = SpecJsonReader.Read(
                "{\"name\": \"robot\"}", "robot.json", "robot JSON", _robotFieldNames, fields => DownMeterJson.Read(fields, "down"));

            Assert.That(none, Is.SameAs(DownMeterSpec.Default));
        }

        [Test]
        public void ABadValueInsideAnotherDocumentNamesItsPath()
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJsonReader.Read(
                "{\"name\": \"robot\", \"down\": {\"downMax\": 0}}",
                "robot.json",
                "robot JSON",
                _robotFieldNames,
                fields => DownMeterJson.Read(fields, "down")));

            Assert.That(e.Item, Is.EqualTo("down.downMax"));
            Assert.That(e.SourceName, Is.EqualTo("robot.json"));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(DownMeterJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var zeroMax = Reject("{\"downMax\": 0}");
            var negativeDecay = Reject("{\"decayPerSecond\": -1}");
            var negativeDowned = Reject("{\"downedSeconds\": -0.5}");
            var negativeInvulnerable = Reject("{\"getUpInvulnerableSeconds\": -1}");
            var text = Reject("{\"downMax\": \"100\"}");
            var unknownItem = Reject("{\"downSeconds\": 2}");

            Assert.That(zeroMax.Item, Is.EqualTo("downMax"));
            Assert.That(zeroMax.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeDecay.Item, Is.EqualTo("decayPerSecond"));
            Assert.That(negativeDowned.Item, Is.EqualTo("downedSeconds"));
            Assert.That(negativeInvulnerable.Item, Is.EqualTo("getUpInvulnerableSeconds"));
            Assert.That(text.Item, Is.EqualTo("downMax"));
            Assert.That(unknownItem.Item, Is.EqualTo("downSeconds"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => DownMeterJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => DownMeterJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => DownMeterJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => DownMeterJson.Read(null, "down"));
            Assert.Throws<ArgumentNullException>(() => DownMeterJson.ReadFields(null));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => DownMeterJson.Parse(json, _source));
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AutosaveJsonTests
    {
        private const string _source = "autosave.json";

        private static readonly string[] _expectedItemNames = { "intervalSeconds", "minGapSeconds", "blockingReasons" };
        private static readonly string[] _expectedReasons = { "combat", "cutscene", "falling" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = AutosaveJson.Parse(
                "{\"intervalSeconds\": 120, \"minGapSeconds\": 15.5, \"blockingReasons\": [\"combat\", \"cutscene\", \"falling\"]}", _source);

            Assert.That(spec.IntervalSeconds, Is.EqualTo(120f));
            Assert.That(spec.MinGapSeconds, Is.EqualTo(15.5f));
            Assert.That(spec.BlockingReasons, Is.EqualTo(_expectedReasons));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = AutosaveJson.Parse("{}", _source);
            var onlyInterval = AutosaveJson.Parse("{\"intervalSeconds\": 0}", _source);

            Assert.That(empty.IntervalSeconds, Is.EqualTo(300f));
            Assert.That(empty.MinGapSeconds, Is.EqualTo(60f));
            Assert.That(empty.BlockingReasons, Is.Empty);

            Assert.That(onlyInterval.IntervalSeconds, Is.EqualTo(0f));
            Assert.That(onlyInterval.SavesOnInterval, Is.False);
            Assert.That(onlyInterval.MinGapSeconds, Is.EqualTo(60f));
        }

        [Test]
        public void AnEmptyReasonListHoldsNothing()
        {
            var spec = AutosaveJson.Parse("{\"blockingReasons\": []}", _source);

            Assert.That(spec.BlockingReasons, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(AutosaveJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(AutosaveJson.ResourcePath, Is.EqualTo("Tuning/autosave"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var negativeInterval = Reject("{\"intervalSeconds\": -1}");
            var textGap = Reject("{\"minGapSeconds\": \"soon\"}");
            var notAList = Reject("{\"blockingReasons\": \"combat\"}");
            var numberReason = Reject("{\"blockingReasons\": [\"combat\", 3]}");
            var emptyReason = Reject("{\"blockingReasons\": [\"combat\", \"\"]}");
            var unknown = Reject("{\"interval\": 60}");

            Assert.That(negativeInterval.Item, Is.EqualTo("intervalSeconds"));
            Assert.That(textGap.Item, Is.EqualTo("minGapSeconds"));
            Assert.That(notAList.Item, Is.EqualTo("blockingReasons"));
            Assert.That(numberReason.Item, Is.EqualTo("blockingReasons[1]"));
            Assert.That(emptyReason.Item, Is.EqualTo("blockingReasons"));
            Assert.That(unknown.Item, Is.EqualTo("interval"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => AutosaveJson.Parse("{\"intervalSeconds\": ", _source));
            Assert.Throws<TuningJsonException>(() => AutosaveJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => AutosaveJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => AutosaveJson.Parse(json, _source));
        }
    }
}

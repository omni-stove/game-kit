using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatSheetJsonTests
    {
        private const string _source = "stats.json";

        private static readonly string[] _expectedItemNames = { "order", "stats" };
        private static readonly string[] _expectedStatItemNames = { "id", "baseValue", "min", "max" };
        private static readonly string[] _outerItemNames = { "baseStats" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = StatSheetJson.Parse(
                "{\"order\": [\"Multiply\", \"Flat\", \"PercentAdd\"],"
                + " \"stats\": [{\"id\": \"moveSpeed\", \"baseValue\": 5, \"min\": 1, \"max\": 12.5},"
                + " {\"id\": \"armor\", \"baseValue\": -2}]}",
                _source);

            Assert.That(spec.Order, Is.EqualTo(new[] { StatModifierKind.Multiply, StatModifierKind.Flat, StatModifierKind.PercentAdd }));
            Assert.That(spec.Stats.Count, Is.EqualTo(2));

            var speed = spec.Find("moveSpeed");
            Assert.That(speed.BaseValue, Is.EqualTo(5f));
            Assert.That(speed.Min, Is.EqualTo(1f));
            Assert.That(speed.Max, Is.EqualTo(12.5f));

            var armor = spec.Find("armor");
            Assert.That(armor.BaseValue, Is.EqualTo(-2f));
            Assert.That(armor.Min, Is.EqualTo(float.NegativeInfinity));
            Assert.That(armor.Max, Is.EqualTo(float.PositiveInfinity));
            Assert.That(spec.Find("missing"), Is.Null);
        }

        [Test]
        public void TheReadSpecDrivesASheet()
        {
            var spec = StatSheetJson.Parse("{\"stats\": [{\"id\": \"attack\", \"baseValue\": 100, \"max\": 180}]}", _source);
            var sheet = new StatSheet(spec);
            sheet.Apply(new StatModifier("attack", "sword", StatModifierKind.Flat, 10f));
            sheet.Apply(new StatModifier("attack", "song", StatModifierKind.PercentAdd, 0.2f));
            sheet.Apply(new StatModifier("attack", "rage", StatModifierKind.Multiply, 1.5f));

            // (100 + 10) × 1.2 × 1.5 = 198 → 上限 180
            Assert.That(sheet.Value("attack"), Is.EqualTo(180f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = StatSheetJson.Parse("{}", _source);
            Assert.That(empty.Order, Is.EqualTo(StatSheetSpec.DefaultOrder));
            Assert.That(empty.Stats, Is.Empty);
            Assert.That(StatSheetJson.Parse("{\"stats\": []}", _source).Stats, Is.Empty);

            var bare = StatSheetJson.Parse("{\"stats\": [{\"id\": \" luck \"}]}", _source).Stats[0];
            Assert.That(bare.Id, Is.EqualTo("luck"));
            Assert.That(bare.BaseValue, Is.EqualTo(StatSpec.DefaultBaseValue));
            Assert.That(bare.Min, Is.EqualTo(StatSpec.DefaultMin));
            Assert.That(bare.Max, Is.EqualTo(StatSpec.DefaultMax));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(StatSheetJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(StatSheetJson.StatItemNames, Is.EqualTo(_expectedStatItemNames));
            Assert.That(StatSheetJson.ResourcePath, Is.EqualTo("Tuning/stats"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var twiceInOrder = Reject("{\"order\": [\"Flat\", \"Flat\", \"Multiply\"]}");
            var shortOrder = Reject("{\"order\": [\"Flat\", \"Multiply\"]}");
            var unknownKind = Reject("{\"order\": [\"Flat\", \"PercentAdd\", \"Divide\"]}");
            var orderNotArray = Reject("{\"order\": \"Flat\"}");
            var noId = Reject("{\"stats\": [{\"baseValue\": 1}]}");
            var maxBelowMin = Reject("{\"stats\": [{\"id\": \"hp\", \"min\": 10, \"max\": 5, \"baseValue\": 10}]}");
            var baseOutside = Reject("{\"stats\": [{\"id\": \"hp\", \"baseValue\": 50, \"max\": 10}]}");
            var minText = Reject("{\"stats\": [{\"id\": \"hp\", \"min\": \"0\"}]}");
            var twice = Reject("{\"stats\": [{\"id\": \"hp\"}, {\"id\": \"hp\", \"baseValue\": 3}]}");
            var unknownStatItem = Reject("{\"stats\": [{\"id\": \"hp\", \"priority\": 1}]}");
            var unknownItem = Reject("{\"modifiers\": []}");

            Assert.That(twiceInOrder.Item, Is.EqualTo("order"));
            Assert.That(twiceInOrder.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(shortOrder.Item, Is.EqualTo("order"));
            Assert.That(unknownKind.Item, Is.EqualTo("order"));
            Assert.That(orderNotArray.Item, Is.EqualTo("order"));
            Assert.That(noId.Item, Is.EqualTo("stats[0].id"));
            Assert.That(maxBelowMin.Item, Is.EqualTo("stats[0].max"));
            Assert.That(maxBelowMin.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(baseOutside.Item, Is.EqualTo("stats[0].baseValue"));
            Assert.That(minText.Item, Is.EqualTo("stats[0].min"));
            Assert.That(twice.Item, Is.EqualTo("stats"));
            Assert.That(unknownStatItem.Item, Is.EqualTo("stats[0].priority"));
            Assert.That(unknownItem.Item, Is.EqualTo("modifiers"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ASheetInsideAnotherFileIsReadFromItsItem()
        {
            var fallback = new StatSheetSpec(stats: new[] { new StatSpec("hp", 1f) });

            var written = ReadInside("{\"baseStats\": {\"stats\": [{\"id\": \"hp\", \"baseValue\": 40, \"min\": 1}]}}", fallback);
            var leftOut = ReadInside("{}", fallback);

            Assert.That(written.Find("hp").BaseValue, Is.EqualTo(40f));
            Assert.That(written.Find("hp").Min, Is.EqualTo(1f));
            Assert.That(leftOut, Is.SameAs(fallback));
        }

        [Test]
        public void ABadValueInsideAnotherFileNamesItsPath()
        {
            var e = Assert.Throws<TuningJsonException>(
                () => ReadInside("{\"baseStats\": {\"stats\": [{\"id\": \"hp\", \"baseValue\": 50, \"max\": 10}]}}", StatSheetSpec.Default));

            Assert.That(e.Item, Is.EqualTo("baseStats.stats[0].baseValue"));
            Assert.Throws<ArgumentNullException>(() => StatSheetJson.Read(null, "baseStats", StatSheetSpec.Default));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => StatSheetJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => StatSheetJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => StatSheetJson.Parse(null, _source));
        }

        private static StatSheetSpec ReadInside(string json, StatSheetSpec fallback)
        {
            return SpecJsonReader.Read(json, _source, "tuning JSON", _outerItemNames, fields => StatSheetJson.Read(fields, "baseStats", fallback));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => StatSheetJson.Parse(json, _source));
        }
    }
}

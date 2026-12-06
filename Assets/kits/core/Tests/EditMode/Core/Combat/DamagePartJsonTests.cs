using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamagePartJsonTests
    {
        private const string _source = "parts.json";

        private static readonly string[] _enemyFieldNames = { "name", "hitParts" };
        private static readonly string[] _expectedItemNames = { "parts" };
        private static readonly string[] _expectedPartItemNames = { "id", "multiplier", "durability", "brokenMultiplier" };

        [Test]
        public void ReadsEveryItem()
        {
            var set = DamagePartJson.Parse(
                "{\"parts\": ["
                + "{\"id\": \"head\", \"multiplier\": 2},"
                + " {\"id\": \" tail \", \"multiplier\": 0.5, \"durability\": 30, \"brokenMultiplier\": 1.5}]}",
                _source);

            Assert.That(set.Parts.Count, Is.EqualTo(2));

            var head = set.Find("head");
            Assert.That(head.Multiplier, Is.EqualTo(2f));
            Assert.That(head.Breakable, Is.False);

            var tail = set.Find("tail");
            Assert.That(tail.Multiplier, Is.EqualTo(0.5f));
            Assert.That(tail.Durability, Is.EqualTo(30));
            Assert.That(tail.BrokenMultiplier, Is.EqualTo(1.5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            Assert.That(DamagePartJson.Parse("{}", _source), Is.SameAs(DamagePartSet.None));
            Assert.That(DamagePartJson.Parse("{\"parts\": []}", _source).Parts, Is.Empty);

            var bare = DamagePartJson.Parse("{\"parts\": [{\"id\": \"body\"}, {\"id\": \"arm\", \"multiplier\": 0.5, \"durability\": 5}]}", _source);
            Assert.That(bare.Parts[0].Multiplier, Is.EqualTo(DamagePart.DefaultMultiplier));
            Assert.That(bare.Parts[0].Durability, Is.EqualTo(DamagePart.DefaultDurability));
            Assert.That(bare.Parts[1].BrokenMultiplier, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheReadSetDrivesACalculatorAndATracker()
        {
            var types = DamageTypeJson.Parse("{\"damageTypes\": [\"physical\"]}", _source);
            var parts = DamagePartJson.Parse("{\"parts\": [{\"id\": \"tail\", \"durability\": 10, \"brokenMultiplier\": 2}]}", _source);
            var tracker = new DamagePartTracker(parts);
            var calculator = new DamageCalculator(types);

            var damage = calculator.Calculate(10f, null, DamageResistanceSet.None, tracker, "tail");
            Assert.That(damage, Is.EqualTo(10));
            Assert.That(tracker.Hit("tail", damage), Is.True);
            Assert.That(calculator.Calculate(10f, null, DamageResistanceSet.None, tracker, "tail"), Is.EqualTo(20));
        }

        [Test]
        public void ReadsAnArrayInsideAnotherDocument()
        {
            var set = SpecJsonReader.Read(
                "{\"name\": \"dragon\", \"hitParts\": [{\"id\": \"wing\", \"durability\": 50}]}",
                "dragon.json",
                "enemy JSON",
                _enemyFieldNames,
                fields => DamagePartJson.Read(fields, "hitParts"));

            Assert.That(set.Find("wing").Durability, Is.EqualTo(50));

            var none = SpecJsonReader.Read(
                "{\"name\": \"dragon\"}", "dragon.json", "enemy JSON", _enemyFieldNames, fields => DamagePartJson.Read(fields, "hitParts"));
            Assert.That(none, Is.SameAs(DamagePartSet.None));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(DamagePartJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(DamagePartJson.PartItemNames, Is.EqualTo(_expectedPartItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noId = Reject("{\"parts\": [{\"multiplier\": 2}]}");
            var negative = Reject("{\"parts\": [{\"id\": \"head\", \"multiplier\": -1}]}");
            var negativeDurability = Reject("{\"parts\": [{\"id\": \"head\", \"durability\": -1}]}");
            var brokenWithoutDurability = Reject("{\"parts\": [{\"id\": \"head\", \"brokenMultiplier\": 2}]}");
            var badBroken = Reject("{\"parts\": [{\"id\": \"head\", \"durability\": 5, \"brokenMultiplier\": -2}]}");
            var twice = Reject("{\"parts\": [{\"id\": \"head\"}, {\"id\": \"head\", \"multiplier\": 2}]}");
            var unknownPartItem = Reject("{\"parts\": [{\"id\": \"head\", \"hp\": 5}]}");
            var unknownItem = Reject("{\"resistances\": []}");

            Assert.That(noId.Item, Is.EqualTo("parts[0].id"));
            Assert.That(negative.Item, Is.EqualTo("parts[0].multiplier"));
            Assert.That(negative.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeDurability.Item, Is.EqualTo("parts[0].durability"));
            Assert.That(brokenWithoutDurability.Item, Is.EqualTo("parts[0].brokenMultiplier"));
            Assert.That(badBroken.Item, Is.EqualTo("parts[0].brokenMultiplier"));
            Assert.That(twice.Item, Is.EqualTo("parts"));
            Assert.That(twice.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(unknownPartItem.Item, Is.EqualTo("parts[0].hp"));
            Assert.That(unknownItem.Item, Is.EqualTo("resistances"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => DamagePartJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => DamagePartJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => DamagePartJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => DamagePartJson.Read(null, "parts"));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => DamagePartJson.Parse(json, _source));
        }
    }
}

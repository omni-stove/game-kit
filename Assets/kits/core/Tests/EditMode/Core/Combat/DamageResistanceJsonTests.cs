using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamageResistanceJsonTests
    {
        private const string _source = "resistances.json";

        private static readonly string[] _enemyFieldNames = { "name", "weakness" };
        private static readonly string[] _expectedItemNames = { "resistances" };
        private static readonly string[] _expectedResistanceItemNames = { "damageTypeId", "kind", "value", "statId" };

        [Test]
        public void ReadsEveryItem()
        {
            var set = DamageResistanceJson.Parse(
                "{\"resistances\": ["
                + "{\"damageTypeId\": \"fire\", \"kind\": \"Multiplier\", \"value\": 0.5},"
                + " {\"damageTypeId\": \" fire \", \"kind\": \"Reduction\", \"value\": 2},"
                + " {\"damageTypeId\": \"ice\", \"statId\": \"iceResist\"}]}",
                _source);

            Assert.That(set.Resistances.Count, Is.EqualTo(3));

            var multiplier = set.Find("fire", DamageResistanceKind.Multiplier);
            Assert.That(multiplier.Value, Is.EqualTo(0.5f));
            Assert.That(multiplier.FromStat, Is.False);
            Assert.That(multiplier.StatId, Is.Empty);

            var reduction = set.Find("fire", DamageResistanceKind.Reduction);
            Assert.That(reduction.Value, Is.EqualTo(2f));

            var fromStat = set.Find("ice", DamageResistanceKind.Multiplier);
            Assert.That(fromStat.FromStat, Is.True);
            Assert.That(fromStat.StatId, Is.EqualTo("iceResist"));
            Assert.That(set.Find("ice", DamageResistanceKind.Reduction), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            Assert.That(DamageResistanceJson.Parse("{}", _source).Resistances, Is.Empty);
            Assert.That(DamageResistanceJson.Parse("{\"resistances\": []}", _source).Resistances, Is.Empty);

            var bare = DamageResistanceJson.Parse(
                "{\"resistances\": [{\"damageTypeId\": \"fire\"}, {\"damageTypeId\": \"ice\", \"kind\": \"Reduction\"}]}", _source);
            Assert.That(bare.Resistances[0].Kind, Is.EqualTo(DamageResistanceKind.Multiplier));
            Assert.That(bare.Resistances[0].Value, Is.EqualTo(DamageResistance.DefaultMultiplier));
            Assert.That(bare.Resistances[1].Value, Is.EqualTo(DamageResistance.DefaultReduction));
        }

        [Test]
        public void TheReadSetDrivesACalculatorWithAStatSheet()
        {
            var types = DamageTypeJson.Parse("{\"damageTypes\": [\"physical\", \"fire\"]}", _source);
            var stats = new StatSheet(StatSheetJson.Parse("{\"stats\": [{\"id\": \"armor\", \"baseValue\": 4}]}", _source));
            var set = DamageResistanceJson.Parse(
                "{\"resistances\": [{\"damageTypeId\": \"fire\", \"value\": 0.5},"
                + " {\"damageTypeId\": \"physical\", \"kind\": \"Reduction\", \"statId\": \"armor\"}]}",
                _source);
            var calculator = new DamageCalculator(types);

            Assert.That(calculator.Calculate(10f, "fire", set, stats), Is.EqualTo(5));
            Assert.That(calculator.Calculate(10f, "physical", set, stats), Is.EqualTo(6));
            Assert.That(calculator.Calculate(10f, null, set, stats), Is.EqualTo(6));
        }

        [Test]
        public void ReadsAnArrayInsideAnotherDocument()
        {
            var set = SpecJsonReader.Read(
                "{\"name\": \"slime\", \"weakness\": [{\"damageTypeId\": \"fire\", \"value\": 2}]}",
                "slime.json",
                "enemy JSON",
                _enemyFieldNames,
                fields => DamageResistanceJson.Read(fields, "weakness"));

            Assert.That(set.Find("fire", DamageResistanceKind.Multiplier).Value, Is.EqualTo(2f));

            var none = SpecJsonReader.Read(
                "{\"name\": \"slime\"}", "slime.json", "enemy JSON", _enemyFieldNames, fields => DamageResistanceJson.Read(fields, "weakness"));
            Assert.That(none, Is.SameAs(DamageResistanceSet.None));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(DamageResistanceJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(DamageResistanceJson.ResistanceItemNames, Is.EqualTo(_expectedResistanceItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noType = Reject("{\"resistances\": [{\"value\": 1}]}");
            var unknownKind = Reject("{\"resistances\": [{\"damageTypeId\": \"fire\", \"kind\": \"Absorb\"}]}");
            var negative = Reject("{\"resistances\": [{\"damageTypeId\": \"fire\", \"value\": -1}]}");
            var valueText = Reject("{\"resistances\": [{\"damageTypeId\": \"fire\", \"value\": \"0.5\"}]}");
            var both = Reject("{\"resistances\": [{\"damageTypeId\": \"fire\", \"value\": 0.5, \"statId\": \"fireResist\"}]}");
            var twice = Reject("{\"resistances\": [{\"damageTypeId\": \"fire\"}, {\"damageTypeId\": \"fire\", \"value\": 0.5}]}");
            var unknownResistanceItem = Reject("{\"resistances\": [{\"damageTypeId\": \"fire\", \"percent\": 50}]}");
            var unknownItem = Reject("{\"damageTypes\": []}");

            Assert.That(noType.Item, Is.EqualTo("resistances[0].damageTypeId"));
            Assert.That(unknownKind.Item, Is.EqualTo("resistances[0].kind"));
            Assert.That(negative.Item, Is.EqualTo("resistances[0].value"));
            Assert.That(negative.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(valueText.Item, Is.EqualTo("resistances[0].value"));
            Assert.That(both.Item, Is.EqualTo("resistances[0].value"));
            Assert.That(twice.Item, Is.EqualTo("resistances"));
            Assert.That(twice.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(unknownResistanceItem.Item, Is.EqualTo("resistances[0].percent"));
            Assert.That(unknownItem.Item, Is.EqualTo("damageTypes"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => DamageResistanceJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => DamageResistanceJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => DamageResistanceJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => DamageResistanceJson.Read(null, "resistances"));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => DamageResistanceJson.Parse(json, _source));
        }
    }
}

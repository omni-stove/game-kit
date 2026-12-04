using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamageTypeJsonTests
    {
        private const string _source = "damage-types.json";

        private static readonly string[] _expectedTypes = { "slash", "fire", "ice" };

        private static readonly string[] _expectedItemNames = { "damageTypes", "defaultDamageType", "rounding", "minimumDamage", "reductionFirst" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = DamageTypeJson.Parse(
                "{\"damageTypes\": [\"slash\", \" fire \", \"ice\"], \"defaultDamageType\": \"ice\","
                + " \"rounding\": \"Floor\", \"minimumDamage\": 1, \"reductionFirst\": true}",
                _source);

            Assert.That(spec.DamageTypes, Is.EqualTo(_expectedTypes));
            Assert.That(spec.DefaultDamageType, Is.EqualTo("ice"));
            Assert.That(spec.Rounding, Is.EqualTo(DamageRounding.Floor));
            Assert.That(spec.MinimumDamage, Is.EqualTo(1));
            Assert.That(spec.ReductionFirst, Is.True);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = DamageTypeJson.Parse("{}", _source);
            Assert.That(empty.DamageTypes, Is.EqualTo(DamageTypeSpec.DefaultDamageTypes));
            Assert.That(empty.DefaultDamageType, Is.EqualTo(DamageTypeSpec.DefaultDamageTypeId));
            Assert.That(empty.Rounding, Is.EqualTo(DamageTypeSpec.DefaultRounding));
            Assert.That(empty.MinimumDamage, Is.EqualTo(DamageTypeSpec.DefaultMinimumDamage));
            Assert.That(empty.ReductionFirst, Is.EqualTo(DamageTypeSpec.DefaultReductionFirst));

            var firstIsDefault = DamageTypeJson.Parse("{\"damageTypes\": [\"fire\", \"ice\"]}", _source);
            Assert.That(firstIsDefault.DefaultDamageType, Is.EqualTo("fire"));
        }

        [Test]
        public void TheReadSpecDrivesACalculator()
        {
            var spec = DamageTypeJson.Parse("{\"damageTypes\": [\"fire\"], \"rounding\": \"Ceiling\"}", _source);
            var resistances = new DamageResistanceSet(new[] { new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.25f) });

            // 10 × 0.25 = 2.5 → 切り上げで 3
            Assert.That(new DamageCalculator(spec).Calculate(10f, "fire", resistances), Is.EqualTo(3));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(DamageTypeJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(DamageTypeJson.ResourcePath, Is.EqualTo("Tuning/damage-types"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var emptyTypes = Reject("{\"damageTypes\": []}");
            var twice = Reject("{\"damageTypes\": [\"fire\", \"fire\"]}");
            var typeNotText = Reject("{\"damageTypes\": [1]}");
            var unknownDefault = Reject("{\"damageTypes\": [\"fire\"], \"defaultDamageType\": \"ice\"}");
            var unknownRounding = Reject("{\"rounding\": \"Half\"}");
            var minimumTwo = Reject("{\"minimumDamage\": 2}");
            var reductionText = Reject("{\"reductionFirst\": \"yes\"}");
            var unknownItem = Reject("{\"resistances\": []}");

            Assert.That(emptyTypes.Item, Is.EqualTo("damageTypes"));
            Assert.That(emptyTypes.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(twice.Item, Is.EqualTo("damageTypes"));
            Assert.That(typeNotText.Item, Is.EqualTo("damageTypes[0]"));
            Assert.That(unknownDefault.Item, Is.EqualTo("defaultDamageType"));
            Assert.That(unknownRounding.Item, Is.EqualTo("rounding"));
            Assert.That(minimumTwo.Item, Is.EqualTo("minimumDamage"));
            Assert.That(minimumTwo.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(reductionText.Item, Is.EqualTo("reductionFirst"));
            Assert.That(unknownItem.Item, Is.EqualTo("resistances"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => DamageTypeJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => DamageTypeJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => DamageTypeJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => DamageTypeJson.Parse(json, _source));
        }
    }
}

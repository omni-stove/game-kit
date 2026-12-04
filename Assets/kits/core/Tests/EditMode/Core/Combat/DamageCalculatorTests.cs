using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamageCalculatorTests
    {
        private static readonly string[] _types = { "physical", "fire", "ice" };
        private static readonly string[] _onlyPhysical = { "physical" };
        private static readonly string[] _duplicateTypes = { "fire", " fire" };
        private static readonly string[] _blankTypes = { "fire", "" };

        [Test]
        public void AHalfMultiplierHalvesTheDamage()
        {
            var calculator = Calculator();
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f));

            Assert.That(calculator.Calculate(10f, "fire", resistances), Is.EqualTo(5));
            Assert.That(calculator.Calculate(10f, "ice", resistances), Is.EqualTo(10), "a type without a resistance takes the full damage");
        }

        [Test]
        public void AResistanceReadFromTheStatSheetTakesEffect()
        {
            var sheet = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("fireResist", 0.5f), new StatSpec("armor", 3f) }));
            var resistances = Set(
                new DamageResistance("fire", DamageResistanceKind.Multiplier, DamageResistance.DefaultMultiplier, "fireResist"),
                new DamageResistance("physical", DamageResistanceKind.Reduction, DamageResistance.DefaultReduction, "armor"));
            var calculator = Calculator();

            Assert.That(calculator.Calculate(10f, "fire", resistances, sheet), Is.EqualTo(5));
            Assert.That(calculator.Calculate(10f, "physical", resistances, sheet), Is.EqualTo(7));

            // 0.5 × 0.5 = 0.25 → 10 × 0.25 = 2.5 → 四捨五入で 3
            sheet.Apply(new StatModifier("fireResist", "potion", StatModifierKind.Multiply, 0.5f));
            Assert.That(calculator.Calculate(10f, "fire", resistances, sheet), Is.EqualTo(3));

            sheet.SetBaseValue("armor", 8f);
            Assert.That(calculator.Calculate(10f, "physical", resistances, sheet), Is.EqualTo(2));
        }

        [Test]
        public void AnUnknownDamageTypeIsRefused()
        {
            var calculator = Calculator();

            var thrown = Assert.Throws<ArgumentException>(() => calculator.Calculate(10f, "poison", DamageResistanceSet.None));
            Assert.That(thrown.ParamName, Is.EqualTo("damageTypeId"));
            Assert.That(thrown.Message, Does.Contain("poison"));
        }

        [Test]
        public void AResistanceToAnUnknownDamageTypeIsRefused()
        {
            var calculator = Calculator();
            var resistances = Set(new DamageResistance("poison", DamageResistanceKind.Multiplier, 0f));

            Assert.Throws<ArgumentException>(() => calculator.Calculate(10f, "fire", resistances));
            Assert.Throws<ArgumentException>(() => calculator.Check(resistances));
            Assert.DoesNotThrow(() => calculator.Check(Set(new DamageResistance("ice", DamageResistanceKind.Multiplier, 0f))));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void ALeftOutDamageTypeUsesTheDefault(string damageTypeId)
        {
            var calculator = new DamageCalculator(new DamageTypeSpec(_types, "fire"));
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 2f));

            Assert.That(calculator.Calculate(10f, damageTypeId, resistances), Is.EqualTo(20));
        }

        [Test]
        public void TheIdIsTrimmed()
        {
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f));

            Assert.That(Calculator().Calculate(10f, " fire ", resistances), Is.EqualTo(5));
        }

        [TestCase(DamageRounding.Nearest, 3)]
        [TestCase(DamageRounding.Floor, 2)]
        [TestCase(DamageRounding.Ceiling, 3)]
        public void TheRoundingComesFromTheSpec(DamageRounding rounding, int expected)
        {
            var calculator = new DamageCalculator(new DamageTypeSpec(_types, rounding: rounding));
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.25f));

            // 10 × 0.25 = 2.5
            Assert.That(calculator.Calculate(10f, "fire", resistances), Is.EqualTo(expected));
        }

        [Test]
        public void NearestRoundsDownBelowTheHalf()
        {
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.24f));

            // 10 × 0.24 = 2.4
            Assert.That(Calculator().Calculate(10f, "fire", resistances), Is.EqualTo(2));
        }

        [Test]
        public void AFloatMultiplierDoesNotTipTheCeilingOver()
        {
            var calculator = new DamageCalculator(new DamageTypeSpec(_types, rounding: DamageRounding.Ceiling));
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.1f));

            // 0.1f は 0.1 よりわずかに大きいが、10 × 0.1 は 1 と読む
            Assert.That(calculator.Calculate(10f, "fire", resistances), Is.EqualTo(1));
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        public void TheMinimumDamageComesFromTheSpec(int minimumDamage, int expected)
        {
            var calculator = new DamageCalculator(new DamageTypeSpec(_types, minimumDamage: minimumDamage));
            var weak = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.01f));
            var immune = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0f));
            var armored = Set(new DamageResistance("fire", DamageResistanceKind.Reduction, 50f));

            Assert.That(calculator.Calculate(10f, "fire", weak), Is.EqualTo(expected));
            Assert.That(calculator.Calculate(10f, "fire", immune), Is.EqualTo(expected));
            Assert.That(calculator.Calculate(10f, "fire", armored), Is.EqualTo(expected));
        }

        [Test]
        public void NoDamageStaysNoDamageEvenWithAMinimum()
        {
            var calculator = new DamageCalculator(new DamageTypeSpec(_types, minimumDamage: 1));

            Assert.That(calculator.Calculate(0f, "fire", DamageResistanceSet.None), Is.EqualTo(0));
        }

        [Test]
        public void TheMultiplierComesBeforeTheReductionByDefault()
        {
            var resistances = Set(
                new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f),
                new DamageResistance("fire", DamageResistanceKind.Reduction, 2f));

            // 10 × 0.5 − 2 = 3
            Assert.That(Calculator().Calculate(10f, "fire", resistances), Is.EqualTo(3));

            // (10 − 2) × 0.5 = 4
            var reductionFirst = new DamageCalculator(new DamageTypeSpec(_types, reductionFirst: true));
            Assert.That(reductionFirst.Calculate(10f, "fire", resistances), Is.EqualTo(4));
        }

        [Test]
        public void ANegativeReductionAddsDamage()
        {
            var resistances = Set(new DamageResistance("ice", DamageResistanceKind.Reduction, -4f));

            Assert.That(Calculator().Calculate(10f, "ice", resistances), Is.EqualTo(14));
        }

        [Test]
        public void ANegativeMultiplierFromAStatDealsNoDamage()
        {
            var sheet = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("fireResist", -1f) }));
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, DamageResistance.DefaultMultiplier, "fireResist"));

            Assert.That(Calculator().Calculate(10f, "fire", resistances, sheet), Is.EqualTo(0));
        }

        [Test]
        public void AStatResistanceWithoutASheetIsRefused()
        {
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, DamageResistance.DefaultMultiplier, "fireResist"));

            var thrown = Assert.Throws<ArgumentNullException>(() => Calculator().Calculate(10f, "fire", resistances));
            Assert.That(thrown.ParamName, Is.EqualTo("stats"));
            Assert.That(Calculator().Calculate(10f, "ice", resistances), Is.EqualTo(10), "a resistance to another type needs no sheet");
        }

        [Test]
        public void AStatTheSheetDoesNotHaveIsRefused()
        {
            var sheet = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("armor", 1f) }));
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, DamageResistance.DefaultMultiplier, "fireResist"));

            Assert.Throws<ArgumentException>(() => Calculator().Calculate(10f, "fire", resistances, sheet));
        }

        [Test]
        public void HugeDamageStopsAtTheLargestInt()
        {
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 10f));

            Assert.That(Calculator().Calculate(1e9f, "fire", resistances), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void TheResultCanBeGivenToHealth()
        {
            var health = new Health(20);
            var resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f));

            health.TakeDamage(Calculator().Calculate(10f, "fire", resistances));

            Assert.That(health.Current, Is.EqualTo(15));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ABadAmountIsRefused(float amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculator().Calculate(amount, "fire", DamageResistanceSet.None));
        }

        [Test]
        public void NullArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new DamageCalculator(null));
            Assert.Throws<ArgumentNullException>(() => Calculator().Calculate(10f, "fire", null));
            Assert.Throws<ArgumentNullException>(() => Calculator().Check(null));
        }

        [Test]
        public void TheDefaultSpecHasOnePhysicalType()
        {
            var spec = DamageTypeSpec.Default;

            Assert.That(spec.DamageTypes, Is.EqualTo(_onlyPhysical));
            Assert.That(spec.DefaultDamageType, Is.EqualTo("physical"));
            Assert.That(spec.Rounding, Is.EqualTo(DamageRounding.Nearest));
            Assert.That(spec.MinimumDamage, Is.EqualTo(0));
            Assert.That(spec.ReductionFirst, Is.False);
            Assert.That(new DamageCalculator(spec).Calculate(7f, null, DamageResistanceSet.None), Is.EqualTo(7));
        }

        [Test]
        public void ABadSpecIsRefused()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => new DamageTypeSpec(Array.Empty<string>())).ParamName, Is.EqualTo("damageTypes"));
            Assert.That(Assert.Throws<ArgumentException>(() => new DamageTypeSpec(_duplicateTypes)).ParamName, Is.EqualTo("damageTypes"));
            Assert.That(Assert.Throws<ArgumentException>(() => new DamageTypeSpec(_blankTypes)).ParamName, Is.EqualTo("damageTypes"));
            Assert.That(Assert.Throws<ArgumentException>(() => new DamageTypeSpec(_types, "poison")).ParamName, Is.EqualTo("defaultDamageType"));
            Assert.That(Assert.Throws<ArgumentException>(() => new DamageTypeSpec(_types, " ")).ParamName, Is.EqualTo("defaultDamageType"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamageTypeSpec(_types, minimumDamage: 2)).ParamName, Is.EqualTo("minimumDamage"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamageTypeSpec(_types, minimumDamage: -1)).ParamName, Is.EqualTo("minimumDamage"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamageTypeSpec(_types, rounding: (DamageRounding)99)).ParamName, Is.EqualTo("rounding"));
        }

        [Test]
        public void ABadResistanceIsRefused()
        {
            Assert.That(
                Assert.Throws<ArgumentException>(() => new DamageResistance(" ", DamageResistanceKind.Multiplier, 1f)).ParamName, Is.EqualTo("damageTypeId"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamageResistance("fire", DamageResistanceKind.Multiplier, -0.5f)).ParamName,
                Is.EqualTo("value"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamageResistance("fire", DamageResistanceKind.Reduction, float.NaN)).ParamName,
                Is.EqualTo("value"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamageResistance("fire", (DamageResistanceKind)5, 1f)).ParamName, Is.EqualTo("kind"));
        }

        [Test]
        public void TwoResistancesOfOneKindToOneTypeAreRefused()
        {
            var thrown = Assert.Throws<ArgumentException>(() => Set(
                new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f),
                new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.8f)));

            Assert.That(thrown.ParamName, Is.EqualTo("resistances"));
            Assert.Throws<ArgumentException>(() => Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f), null));
        }

        private static DamageCalculator Calculator()
        {
            return new DamageCalculator(new DamageTypeSpec(_types));
        }

        private static DamageResistanceSet Set(params DamageResistance[] resistances)
        {
            return new DamageResistanceSet(resistances);
        }
    }
}

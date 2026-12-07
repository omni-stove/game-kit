using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatDamageFormulaTests
    {
        [Test]
        public void TheDefaultIsAttackLessDefense()
        {
            var formula = StatDamageFormula.Default;

            Assert.That(formula.AttackRatio, Is.EqualTo(1f));
            Assert.That(formula.DefenseRatio, Is.EqualTo(1f));
            Assert.That(formula.MinDamage, Is.EqualTo(0));
            Assert.That(formula.Rounding, Is.EqualTo(DamageRounding.Nearest));
            Assert.That(formula.Damage(8, 3), Is.EqualTo(5));
            Assert.That(formula.Damage(3, 8), Is.EqualTo(0), "a stronger defense stops at 0, not below");
        }

        [Test]
        public void TheRatiosScaleTheAttackAndTheDefense()
        {
            var formula = new StatDamageFormula(attackRatio: 0.5f, defenseRatio: 0.25f);

            Assert.That(formula.Difference(20, 4), Is.EqualTo(9d), "20 x 0.5 - 4 x 0.25");
            Assert.That(formula.Damage(20, 4), Is.EqualTo(9));
        }

        [TestCase(DamageRounding.Floor, 6)]
        [TestCase(DamageRounding.Nearest, 7)]
        [TestCase(DamageRounding.Ceiling, 7)]
        public void TheRoundingDecidesWhatAHalfBecomes(DamageRounding rounding, int expected)
        {
            var formula = new StatDamageFormula(defenseRatio: 0.5f, rounding: rounding);

            Assert.That(formula.Damage(8, 3), Is.EqualTo(expected), "8 - 1.5 = 6.5");
        }

        [Test]
        public void NearestRoundsAHalfAwayFromZero()
        {
            Assert.That(StatDamageFormula.Round(4.5, DamageRounding.Nearest), Is.EqualTo(5));
            Assert.That(StatDamageFormula.Round(13.5, DamageRounding.Nearest), Is.EqualTo(14));
            Assert.That(StatDamageFormula.Round(4.4, DamageRounding.Nearest), Is.EqualTo(4));
        }

        [Test]
        public void TheMinimumRaisesAWeakHit()
        {
            var formula = new StatDamageFormula(minDamage: 3);

            Assert.That(formula.Damage(2, 6), Is.EqualTo(3));
            Assert.That(formula.Damage(10, 2), Is.EqualTo(8), "a hit above the minimum is kept");
            Assert.That(formula.AtLeastMinimum(0), Is.EqualTo(3));
        }

        [Test]
        public void TheAmountStaysWithinZeroAndTheLargestInt()
        {
            var formula = StatDamageFormula.Default;

            Assert.That(formula.Damage(int.MaxValue, -1d), Is.EqualTo(int.MaxValue), "the difference is taken in double, so it does not wrap");
            Assert.That(StatDamageFormula.Round(double.PositiveInfinity, DamageRounding.Floor), Is.EqualTo(int.MaxValue));
            Assert.That(StatDamageFormula.Round(-3.5, DamageRounding.Ceiling), Is.EqualTo(0));
        }

        [Test]
        public void ANonFiniteStatIsRefused()
        {
            var formula = StatDamageFormula.Default;

            Assert.That(() => formula.Damage(double.NaN, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => formula.Damage(0, double.PositiveInfinity), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => StatDamageFormula.Round(double.NaN, DamageRounding.Nearest), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ABadSettingIsRefusedAtItsArgument()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new StatDamageFormula(attackRatio: -0.1f)).ParamName, Is.EqualTo("attackRatio"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new StatDamageFormula(defenseRatio: float.NaN)).ParamName, Is.EqualTo("defenseRatio"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new StatDamageFormula(minDamage: -1)).ParamName, Is.EqualTo("minDamage"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new StatDamageFormula(rounding: (DamageRounding)99)).ParamName, Is.EqualTo("rounding"));
        }
    }
}

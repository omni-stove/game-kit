using System;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class BattleFormulaTests
    {
        private static readonly BattleFormulaSpec _formula = new BattleFormulaSpec(variance: 0.1f, criticalChance: 0.05f, criticalMultiplier: 1.5f, guardMultiplier: 0.5f);

        [Test]
        public void TheMiddleRollGivesTheAttackAndDefenseRatios()
        {
            var hit = BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 20f, 4f, 1f, false, 0.5, 0.99);

            Assert.That(hit.Amount, Is.EqualTo(9), "20 x 0.5 - 4 x 0.25");
            Assert.That(hit.Critical, Is.False);
        }

        [Test]
        public void TheLowestRollTakesOffTheVariance()
        {
            var hit = BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 20f, 4f, 1f, false, 0.0, 0.99);

            Assert.That(hit.Amount, Is.EqualTo(8), "9 x 0.9 = 8.1");
        }

        [Test]
        public void ACriticalRollBelowTheChanceMultipliesTheDamage()
        {
            var hit = BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 20f, 4f, 1f, false, 0.5, 0.01);

            Assert.That(hit.Amount, Is.EqualTo(14), "9 x 1.5 = 13.5, rounded away from zero");
            Assert.That(hit.Critical, Is.True);
        }

        [Test]
        public void AnEffectThatCannotBeCriticalIgnoresTheCriticalRoll()
        {
            var effect = new BattleEffectSpec(canCritical: false);

            var hit = BattleFormula.Damage(_formula, effect, 20f, 4f, 1f, false, 0.5, 0.0);

            Assert.That(hit.Amount, Is.EqualTo(9));
            Assert.That(hit.Critical, Is.False);
        }

        [Test]
        public void GuardingHalvesTheDamage()
        {
            var hit = BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 20f, 4f, 1f, true, 0.5, 0.99);

            Assert.That(hit.Amount, Is.EqualTo(5), "9 x 0.5 = 4.5, rounded away from zero");
        }

        [Test]
        public void TheElementRateMultipliesTheDamageAndZeroBlocksIt()
        {
            Assert.That(BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 20f, 4f, 2f, false, 0.5, 0.99).Amount, Is.EqualTo(18));
            Assert.That(BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 20f, 4f, 0f, false, 0.5, 0.99).Amount, Is.EqualTo(0));
        }

        [Test]
        public void PowerAndFlatScaleTheBase()
        {
            var effect = new BattleEffectSpec(power: 2f, flat: 3);

            Assert.That(BattleFormula.Damage(_formula, effect, 20f, 4f, 1f, false, 0.5, 0.99).Amount, Is.EqualTo(21), "9 x 2 + 3");
        }

        [Test]
        public void AStrongerDefenseStillDealsTheMinimumDamage()
        {
            var hit = BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 4f, 400f, 1f, false, 0.5, 0.99);

            Assert.That(hit.Amount, Is.EqualTo(BattleFormulaSpec.DefaultMinDamage));
        }

        [Test]
        public void HealingUsesTheStatTimesPowerPlusFlat()
        {
            Assert.That(BattleFormula.Heal(new BattleEffectSpec(kind: BattleEffectKind.Heal, power: 0f, flat: 20), 50f), Is.EqualTo(20));
            Assert.That(BattleFormula.Heal(new BattleEffectSpec(kind: BattleEffectKind.Heal, power: 1.5f, flat: 2), 10f), Is.EqualTo(17));
        }

        [Test]
        public void RollsOutsideZeroToOneAreRefused()
        {
            Assert.That(
                () => BattleFormula.Damage(_formula, BattleEffectSpec.DefaultAttack, 1f, 1f, 1f, false, 1.0, 0.5),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}

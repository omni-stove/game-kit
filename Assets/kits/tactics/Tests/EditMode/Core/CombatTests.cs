using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;
using static Tactics.Core.Tests.TestContent;

namespace Tactics.Core.Tests
{
    public sealed class CombatTests
    {
        // (2,0) だけが森 (守りの補正 +1)。
        private static readonly string[] _row = { "..f.." };

        private static readonly Cell _left = new Cell(1, 0);
        private static readonly Cell _forest = new Cell(2, 0);
        private static readonly Cell _right = new Cell(3, 0);
        private static readonly Cell _far = new Cell(4, 0);

        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void TheRangeIsCountedInStraightSteps(int distance, bool expected)
        {
            var archer = Units.Find(ArcherId);

            Assert.That(Combat.InRange(archer, new Cell(0, 0), new Cell(distance, 0)), Is.EqualTo(expected));
            Assert.That(Combat.InRange(archer, new Cell(0, 0), new Cell(1, 1)), Is.True, "one across and one down is 2");
        }

        [Test]
        public void DamageIsAttackLessDefenseAndTheDefendersTerrain()
        {
            var rules = RulesSpec.Default;
            var fighter = Units.Find(FighterId);

            Assert.That(Combat.Damage(rules, fighter, fighter, 0), Is.EqualTo(5), "8 - 3");
            Assert.That(Combat.Damage(rules, fighter, fighter, 1), Is.EqualTo(4), "8 - (3 + 1)");
            Assert.That(Combat.Damage(rules, fighter, fighter, -2), Is.EqualTo(7), "8 - (3 - 2)");
        }

        [Test]
        public void DamageNeverFallsBelowTheMinimum()
        {
            var weak = Units.Find(WeakId);
            var tank = Units.Find(TankId);

            Assert.That(Combat.Damage(RulesSpec.Default, weak, tank, 0), Is.EqualTo(1), "2 - 6 is raised to minDamage 1");
            Assert.That(Combat.Damage(new RulesSpec(minDamage: 0), weak, tank, 0), Is.EqualTo(0));
            Assert.That(Combat.Damage(new RulesSpec(minDamage: 3), weak, tank, 0), Is.EqualTo(3));
        }

        // core の式へ移す前に Math.Max(minDamage, attack - (defense + terrain)) が返していた値。
        [TestCase(8, 3, 0, 5)]
        [TestCase(8, 3, 1, 4)]
        [TestCase(8, 3, -2, 7)]
        [TestCase(7, 3, 0, 4)]
        [TestCase(2, 6, 0, 1)]
        [TestCase(2, 3, 0, 1)]
        [TestCase(4, 3, 0, 1)]
        [TestCase(0, 0, 0, 1)]
        [TestCase(10, 0, 0, 10)]
        [TestCase(10, 0, -3, 13)]
        public void TheDefaultRulesKeepTheDamageFromBeforeTheCoreFormula(int attack, int defense, int terrain, int expected)
        {
            var attacker = new UnitSpec("attacker", attack: attack, defense: 0);
            var defender = new UnitSpec("defender", attack: 0, defense: defense);

            Assert.That(Combat.Damage(RulesSpec.Default, attacker, defender, terrain), Is.EqualTo(expected));
        }

        [Test]
        public void TheDefaultRulesUseAPlainDifferenceRoundedDown()
        {
            var formula = RulesSpec.Default.DamageFormula;

            Assert.That(formula.AttackRatio, Is.EqualTo(1f));
            Assert.That(formula.DefenseRatio, Is.EqualTo(1f));
            Assert.That(formula.MinDamage, Is.EqualTo(1));
            Assert.That(formula.Rounding, Is.EqualTo(DamageRounding.Floor));
        }

        [Test]
        public void TheRatiosScaleTheAttackAndTheDefenseWithItsTerrain()
        {
            var fighter = Units.Find(FighterId);

            Assert.That(Combat.Damage(new RulesSpec(attackRatio: 1.5f), fighter, fighter, 0), Is.EqualTo(9), "8 x 1.5 - 3");
            Assert.That(Combat.Damage(new RulesSpec(defenseRatio: 0.5f), fighter, fighter, 1), Is.EqualTo(6), "8 - (3 + 1) x 0.5");
            Assert.That(Combat.Damage(new RulesSpec(defenseRatio: 0.5f), fighter, fighter, 0), Is.EqualTo(6), "8 - 1.5 = 6.5, rounded down");
            Assert.That(
                Combat.Damage(new RulesSpec(defenseRatio: 0.5f, damageRounding: DamageRounding.Nearest), fighter, fighter, 0),
                Is.EqualTo(7),
                "6.5 rounded to the nearest, away from zero");
        }

        [Test]
        public void AHugeAttackOnANegativeTerrainDoesNotWrapAround()
        {
            var huge = new UnitSpec("huge", attack: int.MaxValue, defense: 0);

            Assert.That(Combat.Damage(RulesSpec.Default, huge, huge, -1), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void AMeleeDefenderCountersAnAdjacentAttacker()
        {
            var fighter = Units.Find(FighterId);

            var forecast = Combat.Forecast(RulesSpec.Default, Board(), fighter, _left, 20, fighter, _forest, 20);

            Assert.That(forecast.Damage, Is.EqualTo(4), "8 - (3 + 1 for the forest)");
            Assert.That(forecast.Kills, Is.False);
            Assert.That(forecast.Counters, Is.True);
            Assert.That(forecast.CounterDamage, Is.EqualTo(5), "8 - 3: the attacker stands on plain");
            Assert.That(forecast.CounterKills, Is.False);
        }

        [Test]
        public void ADefenderCannotCounterAnAttackerOutsideItsRange()
        {
            var archer = Units.Find(ArcherId);
            var fighter = Units.Find(FighterId);

            var forecast = Combat.Forecast(RulesSpec.Default, Board(), archer, _left, 16, fighter, _right, 20);

            Assert.That(forecast.Damage, Is.EqualTo(4), "7 - 3");
            Assert.That(forecast.Counters, Is.False, "the fighter reaches only 1 cell, the archer is 2 away");
            Assert.That(forecast.CounterDamage, Is.EqualTo(0));
        }

        [Test]
        public void TheRulesCanTurnCountersOff()
        {
            var fighter = Units.Find(FighterId);

            var forecast = Combat.Forecast(new RulesSpec(counterAttack: false), Board(), fighter, _right, 20, fighter, _far, 20);

            Assert.That(forecast.Damage, Is.EqualTo(5));
            Assert.That(forecast.Counters, Is.False);
            Assert.That(forecast.CounterDamage, Is.EqualTo(0));
        }

        [Test]
        public void TheCounterMultiplierScalesTheCounterAndRoundsDown()
        {
            var fighter = Units.Find(FighterId);
            var striker = new UnitSpec("striker", attack: 10, defense: 0);

            var half = Combat.Forecast(new RulesSpec(counterMultiplier: 0.5f), Board(), fighter, _right, 20, fighter, _far, 20);

            Assert.That(half.CounterDamage, Is.EqualTo(2), "5 x 0.5 = 2.5, rounded down");
            Assert.That(Combat.CounterDamage(new RulesSpec(counterMultiplier: 0.7f), striker, striker, 0), Is.EqualTo(7), "10 x 0.7, not 6.9999");
            Assert.That(Combat.CounterDamage(new RulesSpec(counterMultiplier: 0f), striker, striker, 0), Is.EqualTo(0));
            Assert.That(Combat.CounterDamage(new RulesSpec(counterMultiplier: 2f), striker, striker, 0), Is.EqualTo(20));
        }

        [Test]
        public void AKilledDefenderDoesNotCounter()
        {
            var fighter = Units.Find(FighterId);
            var weak = Units.Find(WeakId);

            var forecast = Combat.Forecast(RulesSpec.Default, Board(), fighter, _right, 20, weak, _far, 4);

            Assert.That(forecast.Damage, Is.EqualTo(8));
            Assert.That(forecast.Kills, Is.True);
            Assert.That(forecast.Counters, Is.False);
        }

        [Test]
        public void TheForecastTellsWhenTheCounterKillsTheAttacker()
        {
            var fighter = Units.Find(FighterId);
            var weak = Units.Find(WeakId);

            var forecast = Combat.Forecast(RulesSpec.Default, Board(), weak, _right, 4, fighter, _far, 20);

            Assert.That(forecast.Damage, Is.EqualTo(1), "2 - 3 is raised to minDamage 1");
            Assert.That(forecast.Counters, Is.True);
            Assert.That(forecast.CounterDamage, Is.EqualTo(8));
            Assert.That(forecast.CounterKills, Is.True);
        }

        private static Board Board()
        {
            return new Board(new MapSpec(_row, Legend, System.Array.Empty<Placement>()), Terrain);
        }
    }
}

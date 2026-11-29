using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsCombatTests
    {
        // (2,0) だけが森 (守りの補正 +1)。
        private static readonly string[] _row = { "..f.." };

        private static readonly TacticsCell _left = new TacticsCell(1, 0);
        private static readonly TacticsCell _forest = new TacticsCell(2, 0);
        private static readonly TacticsCell _right = new TacticsCell(3, 0);
        private static readonly TacticsCell _far = new TacticsCell(4, 0);

        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void TheRangeIsCountedInStraightSteps(int distance, bool expected)
        {
            var archer = Units.Find(ArcherId);

            Assert.That(TacticsCombat.InRange(archer, new TacticsCell(0, 0), new TacticsCell(distance, 0)), Is.EqualTo(expected));
            Assert.That(TacticsCombat.InRange(archer, new TacticsCell(0, 0), new TacticsCell(1, 1)), Is.True, "one across and one down is 2");
        }

        [Test]
        public void DamageIsAttackLessDefenseAndTheDefendersTerrain()
        {
            var rules = TacticsRulesSpec.Default;
            var fighter = Units.Find(FighterId);

            Assert.That(TacticsCombat.Damage(rules, fighter, fighter, 0), Is.EqualTo(5), "8 - 3");
            Assert.That(TacticsCombat.Damage(rules, fighter, fighter, 1), Is.EqualTo(4), "8 - (3 + 1)");
            Assert.That(TacticsCombat.Damage(rules, fighter, fighter, -2), Is.EqualTo(7), "8 - (3 - 2)");
        }

        [Test]
        public void DamageNeverFallsBelowTheMinimum()
        {
            var weak = Units.Find(WeakId);
            var tank = Units.Find(TankId);

            Assert.That(TacticsCombat.Damage(TacticsRulesSpec.Default, weak, tank, 0), Is.EqualTo(1), "2 - 6 is raised to minDamage 1");
            Assert.That(TacticsCombat.Damage(new TacticsRulesSpec(minDamage: 0), weak, tank, 0), Is.EqualTo(0));
            Assert.That(TacticsCombat.Damage(new TacticsRulesSpec(minDamage: 3), weak, tank, 0), Is.EqualTo(3));
        }

        [Test]
        public void AMeleeDefenderCountersAnAdjacentAttacker()
        {
            var fighter = Units.Find(FighterId);

            var forecast = TacticsCombat.Forecast(TacticsRulesSpec.Default, Board(), fighter, _left, 20, fighter, _forest, 20);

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

            var forecast = TacticsCombat.Forecast(TacticsRulesSpec.Default, Board(), archer, _left, 16, fighter, _right, 20);

            Assert.That(forecast.Damage, Is.EqualTo(4), "7 - 3");
            Assert.That(forecast.Counters, Is.False, "the fighter reaches only 1 cell, the archer is 2 away");
            Assert.That(forecast.CounterDamage, Is.EqualTo(0));
        }

        [Test]
        public void TheRulesCanTurnCountersOff()
        {
            var fighter = Units.Find(FighterId);

            var forecast = TacticsCombat.Forecast(new TacticsRulesSpec(counterAttack: false), Board(), fighter, _right, 20, fighter, _far, 20);

            Assert.That(forecast.Damage, Is.EqualTo(5));
            Assert.That(forecast.Counters, Is.False);
            Assert.That(forecast.CounterDamage, Is.EqualTo(0));
        }

        [Test]
        public void TheCounterMultiplierScalesTheCounterAndRoundsDown()
        {
            var fighter = Units.Find(FighterId);
            var striker = new TacticsUnitSpec("striker", attack: 10, defense: 0);

            var half = TacticsCombat.Forecast(new TacticsRulesSpec(counterMultiplier: 0.5f), Board(), fighter, _right, 20, fighter, _far, 20);

            Assert.That(half.CounterDamage, Is.EqualTo(2), "5 x 0.5 = 2.5, rounded down");
            Assert.That(TacticsCombat.CounterDamage(new TacticsRulesSpec(counterMultiplier: 0.7f), striker, striker, 0), Is.EqualTo(7), "10 x 0.7, not 6.9999");
            Assert.That(TacticsCombat.CounterDamage(new TacticsRulesSpec(counterMultiplier: 0f), striker, striker, 0), Is.EqualTo(0));
            Assert.That(TacticsCombat.CounterDamage(new TacticsRulesSpec(counterMultiplier: 2f), striker, striker, 0), Is.EqualTo(20));
        }

        [Test]
        public void AKilledDefenderDoesNotCounter()
        {
            var fighter = Units.Find(FighterId);
            var weak = Units.Find(WeakId);

            var forecast = TacticsCombat.Forecast(TacticsRulesSpec.Default, Board(), fighter, _right, 20, weak, _far, 4);

            Assert.That(forecast.Damage, Is.EqualTo(8));
            Assert.That(forecast.Kills, Is.True);
            Assert.That(forecast.Counters, Is.False);
        }

        [Test]
        public void TheForecastTellsWhenTheCounterKillsTheAttacker()
        {
            var fighter = Units.Find(FighterId);
            var weak = Units.Find(WeakId);

            var forecast = TacticsCombat.Forecast(TacticsRulesSpec.Default, Board(), weak, _right, 4, fighter, _far, 20);

            Assert.That(forecast.Damage, Is.EqualTo(1), "2 - 3 is raised to minDamage 1");
            Assert.That(forecast.Counters, Is.True);
            Assert.That(forecast.CounterDamage, Is.EqualTo(8));
            Assert.That(forecast.CounterKills, Is.True);
        }

        private static TacticsBoard Board()
        {
            return new TacticsBoard(new TacticsMapSpec(_row, Legend, System.Array.Empty<TacticsPlacement>()), Terrain);
        }
    }
}

using System;
using GameKit.Navigation;
using NUnit.Framework;
using static Tactics.Core.Tests.TestContent;

namespace Tactics.Core.Tests
{
    public sealed class ForecastTests
    {
        private static readonly string[] _row = { "..f.." };
        private static readonly string[] _plain = { "..." };

        private static readonly Cell _left = new Cell(1, 0);
        private static readonly Cell _forest = new Cell(2, 0);
        private static readonly Cell _right = new Cell(3, 0);
        private static readonly Cell _far = new Cell(4, 0);

        [Test]
        public void TheForecastKeepsWhatItWasGiven()
        {
            var forecast = new Forecast(7, true, false, 3, true);

            Assert.That(forecast.Damage, Is.EqualTo(7));
            Assert.That(forecast.Kills, Is.True);
            Assert.That(forecast.Counters, Is.False);
            Assert.That(forecast.CounterDamage, Is.EqualTo(3));
            Assert.That(forecast.CounterKills, Is.True);
        }

        [Test]
        public void AnEmptyForecastHasNoDamageAndNoCounter()
        {
            var forecast = default(Forecast);

            Assert.That(forecast.Damage, Is.EqualTo(0));
            Assert.That(forecast.Kills, Is.False);
            Assert.That(forecast.Counters, Is.False);
            Assert.That(forecast.CounterDamage, Is.EqualTo(0));
            Assert.That(forecast.CounterKills, Is.False);
        }

        [TestCase(4, true)]
        [TestCase(5, false)]
        [TestCase(1, true)]
        public void DamageEqualToTheDefendersHealthKills(int defenderHealth, bool kills)
        {
            var fighter = Units.Find(FighterId);

            // 8 - (3 + 1 for the forest) = 4。
            var forecast = Combat.Forecast(RulesSpec.Default, Board(), fighter, _left, 20, fighter, _forest, defenderHealth);

            Assert.That(forecast.Damage, Is.EqualTo(4));
            Assert.That(forecast.Kills, Is.EqualTo(kills));
            Assert.That(forecast.Counters, Is.EqualTo(!kills), "a defender that falls does not counter");
            Assert.That(forecast.CounterDamage, Is.EqualTo(kills ? 0 : 5));
        }

        [TestCase(5, true)]
        [TestCase(6, false)]
        public void ACounterEqualToTheAttackersHealthKillsTheAttacker(int attackerHealth, bool counterKills)
        {
            var fighter = Units.Find(FighterId);

            // 反撃は 8 - 3 = 5 (攻める側は平地)。
            var forecast = Combat.Forecast(RulesSpec.Default, Board(), fighter, _right, attackerHealth, fighter, _far, 20);

            Assert.That(forecast.Counters, Is.True);
            Assert.That(forecast.CounterDamage, Is.EqualTo(5));
            Assert.That(forecast.CounterKills, Is.EqualTo(counterKills));
        }

        [Test]
        public void TheAttackersTerrainLowersTheCounter()
        {
            var fighter = Units.Find(FighterId);

            var forecast = Combat.Forecast(RulesSpec.Default, Board(), fighter, _forest, 20, fighter, _right, 20);

            Assert.That(forecast.Damage, Is.EqualTo(5), "the defender stands on plain");
            Assert.That(forecast.CounterDamage, Is.EqualTo(4), "8 - (3 + 1): the attacker stands in the forest");
        }

        [Test]
        public void TheRulesMinimumDamageAndCounterMultiplierChangeTheForecast()
        {
            var weak = Units.Find(WeakId);
            var tank = Units.Find(TankId);
            var rules = new RulesSpec(minDamage: 4, counterMultiplier: 3f);

            var forecast = Combat.Forecast(rules, Board(), weak, _right, 4, tank, _far, 30);

            Assert.That(forecast.Damage, Is.EqualTo(4), "2 - 6 is raised to minDamage 4, not the default 1");
            Assert.That(forecast.CounterDamage, Is.EqualTo(15), "(5 - 0) x 3");
            Assert.That(forecast.CounterKills, Is.True);
        }

        [Test]
        public void TheForecastOfAGameMatchesWhatTheAttackDoes()
        {
            var content = Build(_plain, null, Player(FighterId, 0, 0), Enemy(FighterId, 1, 0));
            var game = Start(content);
            var player = game.Units[0];
            var enemy = game.Units[1];

            var forecast = game.Forecast(player, player.Cell, enemy);
            Assert.That(game.Attack(player, enemy), Is.True);

            Assert.That(enemy.Health.Current, Is.EqualTo(20 - forecast.Damage));
            Assert.That(player.Health.Current, Is.EqualTo(20 - forecast.CounterDamage));
        }

        [Test]
        public void TheForecastRefusesMissingUnits()
        {
            var fighter = Units.Find(FighterId);

            Assert.Throws<ArgumentNullException>(() => Combat.Forecast(null, Board(), fighter, _left, 20, fighter, _right, 20));
            Assert.Throws<ArgumentNullException>(() => Combat.Forecast(RulesSpec.Default, null, fighter, _left, 20, fighter, _right, 20));
            Assert.Throws<ArgumentNullException>(() => Combat.Forecast(RulesSpec.Default, Board(), fighter, _left, 20, null, _right, 20));
            Assert.Throws<ArgumentNullException>(() => Combat.Forecast(RulesSpec.Default, Board(), null, _left, 20, fighter, _right, 20));
        }

        private static Board Board()
        {
            return new Board(new MapSpec(_row, Legend, Array.Empty<Placement>()), Terrain);
        }
    }
}

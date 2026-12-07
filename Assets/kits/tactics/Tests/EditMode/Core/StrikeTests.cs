using System.Collections.Generic;
using GameKit.Navigation;
using NUnit.Framework;
using static Tactics.Core.Tests.TestContent;

namespace Tactics.Core.Tests
{
    public sealed class StrikeTests
    {
        private static readonly string[] _row = { "...." };

        [Test]
        public void AStrikeKeepsWhoHitWhomAndHowHard()
        {
            var attacker = new Unit(0, Units.Find(FighterId), Faction.Player, new Cell(0, 0));
            var defender = new Unit(1, Units.Find(TankId), Faction.Enemy, new Cell(1, 0));

            var strike = new Strike(attacker, defender, 3, true);

            Assert.That(strike.Attacker, Is.SameAs(attacker));
            Assert.That(strike.Defender, Is.SameAs(defender));
            Assert.That(strike.Damage, Is.EqualTo(3));
            Assert.That(strike.IsCounter, Is.True);
        }

        [Test]
        public void AnAttackThatIsCounteredGivesTwoStrikesWithTheSidesSwapped()
        {
            var game = Start(Build(_row, null, Player(FighterId, 0, 0), Enemy(FighterId, 1, 0)));
            var strikes = Record(game);
            var player = game.Units[0];
            var enemy = game.Units[1];

            Assert.That(game.Attack(player, enemy), Is.True);

            Assert.That(strikes, Has.Count.EqualTo(2));
            Assert.That(strikes[0].Attacker, Is.SameAs(player));
            Assert.That(strikes[0].Defender, Is.SameAs(enemy));
            Assert.That(strikes[0].Damage, Is.EqualTo(5), "8 - 3");
            Assert.That(strikes[0].IsCounter, Is.False);
            Assert.That(strikes[1].Attacker, Is.SameAs(enemy));
            Assert.That(strikes[1].Defender, Is.SameAs(player));
            Assert.That(strikes[1].Damage, Is.EqualTo(5));
            Assert.That(strikes[1].IsCounter, Is.True);
        }

        [Test]
        public void AKillingAttackGivesOneStrike()
        {
            var game = Start(Build(_row, null, Player(FighterId, 0, 0), Enemy(WeakId, 1, 0), Enemy(WeakId, 3, 0)));
            var strikes = Record(game);

            Assert.That(game.Attack(game.Units[0], game.Units[1]), Is.True);

            Assert.That(strikes, Has.Count.EqualTo(1));
            Assert.That(strikes[0].Damage, Is.EqualTo(8), "the full damage, though the defender had only 4 health");
            Assert.That(strikes[0].IsCounter, Is.False);
        }

        [Test]
        public void TheRulesDecideTheStrikesDamageAndWhetherACounterComes()
        {
            var rules = new RulesSpec(minDamage: 3, counterAttack: false);
            var game = Start(Build(_row, rules, Player(WeakId, 0, 0), Enemy(TankId, 1, 0)));
            var strikes = Record(game);

            Assert.That(game.Attack(game.Units[0], game.Units[1]), Is.True);

            Assert.That(strikes, Has.Count.EqualTo(1), "counterAttack false leaves the attack unanswered");
            Assert.That(strikes[0].Damage, Is.EqualTo(3), "2 - 6 is raised to minDamage 3");
        }

        [Test]
        public void TheCounterStrikeUsesTheCounterMultiplier()
        {
            var rules = new RulesSpec(counterMultiplier: 0.5f);
            var game = Start(Build(_row, rules, Player(FighterId, 0, 0), Enemy(FighterId, 1, 0)));
            var strikes = Record(game);

            Assert.That(game.Attack(game.Units[0], game.Units[1]), Is.True);

            Assert.That(strikes[1].IsCounter, Is.True);
            Assert.That(strikes[1].Damage, Is.EqualTo(2), "5 x 0.5 = 2.5, rounded down");
        }

        private static List<Strike> Record(Game game)
        {
            var strikes = new List<Strike>();
            game.UnitAttacked += strikes.Add;
            return strikes;
        }
    }
}

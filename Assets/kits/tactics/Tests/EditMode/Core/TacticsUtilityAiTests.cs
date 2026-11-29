using System;
using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsUtilityAiTests
    {
        private static readonly string[] _row =
        {
            "........",
        };

        private static readonly string[] _open =
        {
            ".....",
            ".....",
            ".....",
        };

        private static readonly string[] _walled =
        {
            ".....",
            "..#..",
            ".....",
        };

        private static readonly TacticsCell _cell00 = new TacticsCell(0, 0);
        private static readonly TacticsCell _cell10 = new TacticsCell(1, 0);
        private static readonly TacticsCell _cell30 = new TacticsCell(3, 0);
        private static readonly TacticsCell _cell50 = new TacticsCell(5, 0);
        private static readonly TacticsCell _cell60 = new TacticsCell(6, 0);
        private static readonly TacticsCell _cell21 = new TacticsCell(2, 1);

        [Test]
        public void ItAttacksTheTargetItCanKill()
        {
            var game = Game(_open, Profile(killWeight: 10f), Player(WeakId, 1, 1), Player(FighterId, 3, 1), Enemy(FighterId, 2, 1));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[2]);

            Assert.That(plan.Destination, Is.EqualTo(_cell21), "both targets are in range from where it stands");
            Assert.That(plan.Target, Is.SameAs(game.Units[0]));
        }

        [Test]
        public void WithoutAKillWeightItAttacksForTheMostDamage()
        {
            var game = Game(_open, Profile(killWeight: 0f), Player(WeakId, 1, 1), Player(FighterId, 3, 1), Enemy(FighterId, 2, 1));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[2]);

            Assert.That(plan.Destination, Is.EqualTo(_cell21));
            Assert.That(plan.Target, Is.SameAs(game.Units[1]), "damage past the weak unit's 4 health does not count");
        }

        [Test]
        public void WithoutADangerWeightItStepsInToAttack()
        {
            var game = Game(_row, Profile(dangerWeight: 0f, approachWeight: 1f), Player(FighterId, 0, 0), Enemy(FighterId, 4, 0));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell10));
            Assert.That(plan.Target, Is.SameAs(game.Units[0]));
        }

        [Test]
        public void AHeavyDangerWeightPicksACellTheEnemiesCannotReach()
        {
            var game = Game(_row, Profile(dangerWeight: 10f, approachWeight: 1f), Player(FighterId, 0, 0), Enemy(FighterId, 4, 0));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell50), "the nearest cell out of the fighter's reach");
            Assert.That(plan.HasTarget, Is.False);
        }

        [Test]
        public void AWaitingAiStaysPutWhileNoEnemyIsWithinMoveAndRange()
        {
            var game = Game(_row, Profile(approachWeight: 1f, waitUntilInRange: true), Player(FighterId, 0, 0), Enemy(FighterId, 6, 0));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell60));
            Assert.That(plan.HasTarget, Is.False);
        }

        [Test]
        public void ANonWaitingAiApproachesFromTheSameCell()
        {
            var game = Game(_row, Profile(approachWeight: 1f, waitUntilInRange: false), Player(FighterId, 0, 0), Enemy(FighterId, 6, 0));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell30));
            Assert.That(plan.HasTarget, Is.False);
        }

        [Test]
        public void AWaitingAiActsOnceAnEnemyIsWithinMoveAndRange()
        {
            var game = Game(_row, Profile(approachWeight: 1f, waitUntilInRange: true), Player(FighterId, 0, 0), Enemy(FighterId, 4, 0));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell10));
            Assert.That(plan.Target, Is.SameAs(game.Units[0]));
        }

        [Test]
        public void TheGameKeepsAWaitingEnemyInPlaceDuringTheEnemyPhase()
        {
            var game = Game(_row, Profile(approachWeight: 1f, waitUntilInRange: true), Player(FighterId, 0, 0), Enemy(FighterId, 6, 0));
            var enemy = game.Units[1];

            game.EndPlayerPhase();
            game.StepEnemy();

            Assert.That(enemy.Cell, Is.EqualTo(_cell60));
            Assert.That(game.Units[0].Health.Current, Is.EqualTo(20));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
        }

        [Test]
        public void ATieGoesToTheCheapestMove()
        {
            var game = Game(_open, Profile(approachWeight: 1f), Player(FighterId, 2, 0), Enemy(FighterId, 2, 2));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell21));
            Assert.That(plan.Target, Is.SameAs(game.Units[0]));
        }

        [Test]
        public void ATieInCostGoesToTheFirstCellInRowOrder()
        {
            var game = Game(_walled, Profile(approachWeight: 1f), Player(FighterId, 2, 0), Enemy(FighterId, 2, 2));
            var ai = new TacticsUtilityAi();

            var plan = ai.Plan(game, game.Units[1]);
            var again = ai.Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell10));
            Assert.That(plan.Target, Is.SameAs(game.Units[0]));
            Assert.That(again.Destination, Is.EqualTo(plan.Destination), "the same board gives the same move");
            Assert.That(again.Target, Is.SameAs(plan.Target));
        }

        [Test]
        public void WithEveryWeightZeroItWaitsWhereItStands()
        {
            var game = Game(_row, Profile(damageWeight: 0f, killWeight: 0f), Player(FighterId, 0, 0), Enemy(FighterId, 1, 0));

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(plan.Destination, Is.EqualTo(_cell10));
            Assert.That(plan.HasTarget, Is.False, "not attacking is looked at before attacking from the same cell");
        }

        [Test]
        public void TheGameCarriesOutThePlan()
        {
            var game = Game(_row, Profile(dangerWeight: 0f, approachWeight: 1f), Player(FighterId, 0, 0), Enemy(FighterId, 4, 0));

            game.EndPlayerPhase();
            game.StepEnemy();

            Assert.That(game.Units[1].Cell, Is.EqualTo(_cell10));
            Assert.That(game.Units[0].Health.Current, Is.EqualTo(15), "8 attack against 3 defense");
            Assert.That(game.Units[0].Cell, Is.EqualTo(_cell00));
        }

        [Test]
        public void ADeadUnitWaitsWhereItLies()
        {
            var game = Game(_row, Profile(), Player(FighterId, 0, 0), Enemy(WeakId, 1, 0), Enemy(FighterId, 5, 0));
            game.Attack(game.Units[0], game.Units[1]);

            var plan = new TacticsUtilityAi().Plan(game, game.Units[1]);

            Assert.That(game.Units[1].IsDead, Is.True);
            Assert.That(plan.Destination, Is.EqualTo(_cell10));
            Assert.That(plan.HasTarget, Is.False);
        }

        [Test]
        public void ItRejectsNullAndUnitsOfAnotherGame()
        {
            var game = Game(_row, Profile(), Player(FighterId, 0, 0), Enemy(FighterId, 4, 0));
            var other = Game(_row, Profile(), Player(FighterId, 0, 0), Enemy(FighterId, 4, 0));
            var ai = new TacticsUtilityAi();

            Assert.Throws<ArgumentNullException>(() => ai.Plan(null, game.Units[1]));
            Assert.Throws<ArgumentNullException>(() => ai.Plan(game, null));
            Assert.Throws<ArgumentException>(() => ai.Plan(game, other.Units[1]));
        }

        // テストの種類は aiId を書かず既定の aggressive を引くので、その Id で重みを差し替える。キットの ai.json を調整してもテストの期待値が動かないようにするため。
        private static TacticsAiSpec Profile(
            float damageWeight = 1f,
            float killWeight = 10f,
            float dangerWeight = 0f,
            float approachWeight = 0f,
            bool waitUntilInRange = false)
        {
            return new TacticsAiSpec(TacticsAiCatalog.AggressiveId, damageWeight, killWeight, dangerWeight, approachWeight, waitUntilInRange);
        }

        private static TacticsGame Game(string[] rows, TacticsAiSpec profile, params TacticsPlacement[] units)
        {
            var content = new TacticsContent(
                TacticsRulesSpec.Default,
                Terrain,
                Units,
                new TacticsAiCatalog(new[] { profile }),
                new TacticsMapSpec(rows, Legend, units));
            return Start(content, new TacticsUtilityAi());
        }
    }
}

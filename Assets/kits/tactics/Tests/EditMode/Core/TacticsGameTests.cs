using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsGameTests
    {
        private static readonly string[] _open =
        {
            ".....",
            ".....",
            ".....",
        };

        private static readonly string[] _enemyMoveAndAttackLog =
        {
            "moved 1 (4, 1)>(3, 1)>(2, 1)",
            "attacked 1>0 5",
            "countered 0>1 5",
            "phase Player 2",
        };

        private static readonly string[] _movedTwiceLog = { "moved 0 (0, 1)>(1, 1)>(2, 1)" };
        private static readonly string[] _moveAttackCounterLog =
        {
            "moved 0 (0, 1)>(1, 1)>(2, 1)>(3, 1)",
            "attacked 0>2 5",
            "countered 2>0 5",
        };

        private static readonly string[] _phasePlayer1Log = { "phase Player 1" };
        private static readonly string[] _phaseEnemy1Log = { "phase Enemy 1" };
        private static readonly string[] _movedThenPhasesLog = { "moved 0 (0, 1)>(1, 1)", "phase Enemy 1", "phase Player 2" };
        private static readonly int[] _askedFirst = { 1 };
        private static readonly int[] _askedBoth = { 1, 2 };
        private static readonly string[] _phasePlayer2Log = { "phase Player 2" };
        private static readonly string[] _wonLog = { "attacked 0>2 8", "killed 2", "ended Won" };
        private static readonly string[] _enemyKillLog = { "attacked 1>0 8", "killed 0", "ended Defeated" };
        private static readonly string[] _counterKillLog = { "attacked 0>1 1", "countered 1>0 8", "killed 0", "ended Defeated" };
        private static readonly string[] _turnLimitLog = { "phase Enemy 1", "phase Player 2", "phase Enemy 2", "ended TurnLimit" };

        private static readonly TacticsCell _cell01 = new TacticsCell(0, 1);
        private static readonly TacticsCell _cell11 = new TacticsCell(1, 1);
        private static readonly TacticsCell _cell21 = new TacticsCell(2, 1);
        private static readonly TacticsCell _cell31 = new TacticsCell(3, 1);
        private static readonly TacticsCell _cell41 = new TacticsCell(4, 1);

        [Test]
        public void StartBeginsTurnOneWithThePlayerPhase()
        {
            var game = new TacticsGame(TwoFightersAgainstOne(), new TacticsTestPlanner());
            var log = Record(game);

            Assert.That(game.IsStarted, Is.False);
            Assert.That(game.Wait(game.Units[0]), Is.False, "nothing can be done before Start");

            game.Start();

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(game.Turn, Is.EqualTo(1));
            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.None));
            Assert.That(log, Is.EqualTo(_phasePlayer1Log));
            Assert.Throws<InvalidOperationException>(() => game.Start());
        }

        [Test]
        public void TheUnitsFollowTheMapPlacements()
        {
            var game = Start(TwoFightersAgainstOne());

            Assert.That(game.Units, Has.Count.EqualTo(3));
            Assert.That(game.Units[2].Index, Is.EqualTo(2));
            Assert.That(game.Units[2].Team, Is.EqualTo(TacticsTeam.Enemy));
            Assert.That(game.Units[2].Cell, Is.EqualTo(_cell41));
            Assert.That(game.Units[2].Health.Current, Is.EqualTo(20));
            Assert.That(game.UnitAt(_cell41), Is.SameAs(game.Units[2]));
            Assert.That(game.UnitAt(_cell21), Is.Null);
        }

        [Test]
        public void MoveReturnsThePathAndTellsIt()
        {
            var game = Start(TwoFightersAgainstOne());
            var log = Record(game);
            var unit = game.Units[0];

            Assert.That(game.Move(unit, _cell21, out var path), Is.True);

            Assert.That(path, Is.EqualTo(new[] { _cell01, _cell11, _cell21 }));
            Assert.That(unit.Cell, Is.EqualTo(_cell21));
            Assert.That(unit.HasMoved, Is.True);
            Assert.That(unit.HasActed, Is.False);
            Assert.That(log, Is.EqualTo(_movedTwiceLog));
            Assert.That(game.Move(unit, _cell11, out _), Is.False, "a unit moves once a phase");
        }

        [Test]
        public void AMoveCanBeTakenBackBeforeActing()
        {
            var game = Start(TwoFightersAgainstOne());
            var unit = game.Units[0];
            game.Move(unit, _cell21, out _);

            Assert.That(game.CancelMove(unit), Is.True);

            Assert.That(unit.Cell, Is.EqualTo(_cell01));
            Assert.That(unit.HasMoved, Is.False);
            Assert.That(game.Move(unit, new TacticsCell(1, 0), out _), Is.True, "after taking it back the unit may move again");
        }

        [Test]
        public void AMoveCannotBeTakenBackAfterActing()
        {
            var game = Start(TwoFightersAgainstOne());
            var unit = game.Units[0];
            game.Move(unit, _cell21, out _);
            game.Wait(unit);

            Assert.That(game.CancelMove(unit), Is.False);
            Assert.That(unit.Cell, Is.EqualTo(_cell21));
        }

        [Test]
        public void AMoveCannotBeTakenBackOntoACellAnotherUnitNowHolds()
        {
            var game = Start(TwoFightersAgainstOne());
            var unit = game.Units[0];
            var friend = game.Units[1];
            game.Move(unit, _cell21, out _);
            game.Move(friend, _cell01, out _);

            Assert.That(game.CancelMove(unit), Is.False);
            Assert.That(unit.Cell, Is.EqualTo(_cell21));
            Assert.That(unit.HasMoved, Is.True);
            Assert.That(game.UnitAt(_cell01), Is.SameAs(friend));
        }

        [Test]
        public void AMoveNotTakenCannotBeTakenBack()
        {
            var game = Start(TwoFightersAgainstOne());

            Assert.That(game.CancelMove(game.Units[0]), Is.False);
        }

        [Test]
        public void MovesOutsideTheRulesChangeNothing()
        {
            var game = Start(TwoFightersAgainstOne());
            var log = Record(game);
            var unit = game.Units[0];
            var enemy = game.Units[2];

            Assert.That(game.Move(unit, new TacticsCell(4, 0), out var path), Is.False, "5 steps away, but the fighter moves 3");
            Assert.That(path, Is.Null);
            Assert.That(game.Move(unit, new TacticsCell(0, 2), out _), Is.False, "a friend stands there");
            Assert.That(game.Move(unit, new TacticsCell(-1, 1), out _), Is.False, "outside the board");
            Assert.That(game.Move(enemy, _cell31, out _), Is.False, "an enemy cannot be moved in the player phase");
            Assert.That(game.CancelMove(enemy), Is.False);
            Assert.That(game.Wait(enemy), Is.False);
            Assert.That(game.StepEnemy(), Is.False, "enemies do not step in the player phase");

            Assert.That(unit.Cell, Is.EqualTo(_cell01));
            Assert.That(unit.HasMoved, Is.False);
            Assert.That(enemy.Cell, Is.EqualTo(_cell41));
            Assert.That(enemy.HasActed, Is.False);
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void AttacksOutsideTheRulesChangeNothing()
        {
            var game = Start(TwoFightersAgainstOne());
            var log = Record(game);
            var unit = game.Units[0];

            Assert.That(game.Attack(unit, game.Units[2]), Is.False, "the enemy is 4 cells away");
            Assert.That(game.Attack(unit, game.Units[1]), Is.False, "a friend is not attacked");
            Assert.That(game.Attack(game.Units[2], unit), Is.False, "an enemy does not attack in the player phase");

            Assert.That(game.Units[2].Health.Current, Is.EqualTo(20));
            Assert.That(game.Units[1].Health.Current, Is.EqualTo(20));
            Assert.That(unit.HasActed, Is.False);
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void AUnitThatHasActedCannotActAgain()
        {
            var game = Start(TwoFightersAgainstOne());
            var unit = game.Units[0];

            Assert.That(game.Wait(unit), Is.True);

            Assert.That(unit.HasActed, Is.True);
            Assert.That(unit.HasMoved, Is.True);
            Assert.That(game.Wait(unit), Is.False);
            Assert.That(game.Move(unit, _cell11, out _), Is.False);
            Assert.That(unit.Cell, Is.EqualTo(_cell01));
        }

        [Test]
        public void TheUnitsOfAnotherGameAreRefused()
        {
            var game = Start(TwoFightersAgainstOne());
            var other = Start(TwoFightersAgainstOne());

            Assert.Throws<ArgumentException>(() => game.Wait(other.Units[0]));
            Assert.Throws<ArgumentNullException>(() => game.Wait(null));
            Assert.Throws<ArgumentException>(() => game.Attack(game.Units[0], other.Units[2]));
        }

        [Test]
        public void AnAttackHitsAndTheDefenderCountersBack()
        {
            var game = Start(Build(_open, null, Player(FighterId, 0, 1), Player(FighterId, 0, 2), Enemy(FighterId, 4, 1)));
            var log = Record(game);
            var unit = game.Units[0];
            var enemy = game.Units[2];
            game.Move(unit, _cell31, out _);

            Assert.That(game.TargetsFrom(unit, unit.Cell), Is.EqualTo(new[] { enemy }));
            Assert.That(game.Attack(unit, enemy), Is.True);

            Assert.That(enemy.Health.Current, Is.EqualTo(15), "20 - (8 - 3)");
            Assert.That(unit.Health.Current, Is.EqualTo(15), "the counter: 20 - (8 - 3)");
            Assert.That(unit.HasActed, Is.True);
            Assert.That(game.CancelMove(unit), Is.False);
            Assert.That(log, Is.EqualTo(_moveAttackCounterLog));
        }

        [Test]
        public void ThePhaseEndsByItselfOnceEveryPlayerHasActed()
        {
            var game = Start(TwoFightersAgainstOne());
            var log = Record(game);

            game.Wait(game.Units[0]);
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player), "one player still has to act");

            game.Wait(game.Units[1]);

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Enemy));
            Assert.That(game.Turn, Is.EqualTo(1));
            Assert.That(log, Is.EqualTo(_phaseEnemy1Log));
        }

        [Test]
        public void WithoutAutoEndThePlayerEndsThePhase()
        {
            var game = Start(Build(_open, new TacticsRulesSpec(autoEndTurn: false), Player(FighterId, 0, 1), Player(FighterId, 0, 2), Enemy(FighterId, 4, 1)));

            game.Wait(game.Units[0]);
            game.Wait(game.Units[1]);
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));

            Assert.That(game.EndPlayerPhase(), Is.True);

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Enemy));
            Assert.That(game.EndPlayerPhase(), Is.False, "the player phase has already ended");
        }

        [Test]
        public void EnemiesStepOneAtATimeAndThenTheNextTurnBegins()
        {
            var planner = new TacticsTestPlanner();
            var game = Start(Build(_open, null, Player(FighterId, 0, 1), Enemy(FighterId, 4, 0), Enemy(FighterId, 4, 2)), planner);
            var log = Record(game);
            game.Move(game.Units[0], _cell11, out _);
            game.EndPlayerPhase();

            Assert.That(game.StepEnemy(), Is.True);
            Assert.That(planner.Asked, Is.EqualTo(_askedFirst));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Enemy), "one enemy still has to act");

            Assert.That(game.StepEnemy(), Is.True);

            Assert.That(planner.Asked, Is.EqualTo(_askedBoth));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(game.Turn, Is.EqualTo(2));
            Assert.That(game.Units[0].HasMoved, Is.False, "the new phase lets the player move again");
            Assert.That(game.Units[0].OriginCell, Is.EqualTo(_cell11));
            Assert.That(log, Is.EqualTo(_movedThenPhasesLog));
            Assert.That(game.StepEnemy(), Is.False);
        }

        [Test]
        public void AnEnemyMovesAlongItsPathAndAttacks()
        {
            var planner = new TacticsTestPlanner((g, unit) => new TacticsPlan(_cell21, g.UnitAt(_cell11)));
            var game = Start(Build(_open, null, Player(FighterId, 1, 1), Enemy(FighterId, 4, 1)), planner);
            game.EndPlayerPhase();
            var log = Record(game);

            game.StepEnemy();

            Assert.That(game.Units[1].Cell, Is.EqualTo(_cell21));
            Assert.That(game.Units[0].Health.Current, Is.EqualTo(15));
            Assert.That(game.Units[1].Health.Current, Is.EqualTo(15), "the player counters in the enemy phase too");
            Assert.That(log, Is.EqualTo(_enemyMoveAndAttackLog));
        }

        [Test]
        public void APlanAgainstTheRulesIsTakenAsWaiting()
        {
            var planner = new TacticsTestPlanner((g, unit) => new TacticsPlan(new TacticsCell(0, 0), g.Units[0]));
            var game = Start(Build(_open, null, Player(FighterId, 1, 1), Enemy(FighterId, 4, 1)), planner);
            game.EndPlayerPhase();
            var log = Record(game);

            Assert.That(game.StepEnemy(), Is.True);

            Assert.That(game.Units[1].Cell, Is.EqualTo(_cell41), "(0,0) is 5 steps away");
            Assert.That(game.Units[0].Health.Current, Is.EqualTo(20));
            Assert.That(log, Is.EqualTo(_phasePlayer2Log));
        }

        [Test]
        public void APlanWithATargetOutOfRangeOnlyMoves()
        {
            var planner = new TacticsTestPlanner((g, unit) => new TacticsPlan(_cell31, g.Units[0]));
            var game = Start(Build(_open, null, Player(FighterId, 0, 1), Enemy(FighterId, 4, 1)), planner);
            game.EndPlayerPhase();

            game.StepEnemy();

            Assert.That(game.Units[1].Cell, Is.EqualTo(_cell31));
            Assert.That(game.Units[0].Health.Current, Is.EqualTo(20));
        }

        [Test]
        public void DefeatingTheLastEnemyWins()
        {
            var game = Start(Build(_open, null, Player(FighterId, 1, 1), Player(FighterId, 0, 2), Enemy(WeakId, 2, 1)));
            var log = Record(game);

            Assert.That(game.Attack(game.Units[0], game.Units[2]), Is.True);

            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.Won));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Ended));
            Assert.That(game.IsRunning, Is.False);
            Assert.That(game.Units[2].IsDead, Is.True);
            Assert.That(game.UnitAt(_cell21), Is.Null, "a defeated unit leaves the board");
            Assert.That(log, Is.EqualTo(_wonLog));

            Assert.That(game.Wait(game.Units[1]), Is.False, "nothing can be done after the end");
            Assert.That(game.EndPlayerPhase(), Is.False);
            Assert.That(game.StepEnemy(), Is.False);
        }

        [Test]
        public void LosingTheLastPlayerToAnEnemyIsADefeat()
        {
            var game = Start(Build(_open, null, Player(WeakId, 1, 1), Enemy(FighterId, 2, 1)), TacticsTestPlanner.AttackFromHere());
            game.EndPlayerPhase();
            var log = Record(game);

            Assert.That(game.StepEnemy(), Is.True);

            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.Defeated));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Ended));
            Assert.That(log, Is.EqualTo(_enemyKillLog));
        }

        [Test]
        public void LosingTheLastPlayerToACounterIsADefeat()
        {
            var game = Start(Build(_open, null, Player(WeakId, 1, 1), Enemy(FighterId, 2, 1)));
            var log = Record(game);

            Assert.That(game.Attack(game.Units[0], game.Units[1]), Is.True);

            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.Defeated));
            Assert.That(game.Units[1].Health.Current, Is.EqualTo(19), "2 - 3 is raised to minDamage 1");
            Assert.That(log, Is.EqualTo(_counterKillLog));
        }

        [Test]
        public void PassingTheTurnLimitEndsTheGame()
        {
            var game = Start(Build(_open, new TacticsRulesSpec(turnLimit: 2), Player(FighterId, 0, 1), Enemy(FighterId, 4, 1)));
            var log = Record(game);

            game.EndPlayerPhase();
            game.StepEnemy();
            Assert.That(game.Turn, Is.EqualTo(2));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player), "turn 2 is within the limit");

            game.EndPlayerPhase();
            game.StepEnemy();

            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.TurnLimit));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Ended));
            Assert.That(game.Turn, Is.EqualTo(2), "turn 3 never begins");
            Assert.That(log, Is.EqualTo(_turnLimitLog));
        }

        [Test]
        public void WithoutATurnLimitTheTurnsGoOn()
        {
            var game = Start(Build(_open, null, Player(FighterId, 0, 1), Enemy(FighterId, 4, 1)));

            for (var i = 0; i < 30; i++)
            {
                game.EndPlayerPhase();
                game.StepEnemy();
            }

            Assert.That(game.Turn, Is.EqualTo(31));
            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.None));
        }

        [Test]
        public void TheEnemyRangeCanBeReadInThePlayerPhase()
        {
            var game = Start(TwoFightersAgainstOne());

            var range = game.Reachable(game.Units[2]);

            Assert.That(range.Origin, Is.EqualTo(_cell41));
            Assert.That(range.CanStop(_cell11), Is.True, "3 steps from (4,1)");
            Assert.That(range.CanStop(_cell01), Is.False, "a player stands there");
        }

        private static TacticsContent TwoFightersAgainstOne()
        {
            return Build(_open, null, Player(FighterId, 0, 1), Player(FighterId, 0, 2), Enemy(FighterId, 4, 1));
        }

        private static List<string> Record(TacticsGame game)
        {
            var log = new List<string>();
            game.PhaseStarted += (phase, turn) => log.Add("phase " + phase + " " + turn);
            game.UnitMoved += (unit, path) => log.Add("moved " + unit.Index + " " + string.Join(">", path.Select(cell => cell.ToString())));
            game.UnitAttacked += strike => log.Add(
                (strike.IsCounter ? "countered " : "attacked ") + strike.Attacker.Index + ">" + strike.Defender.Index + " " + strike.Damage);
            game.UnitKilled += unit => log.Add("killed " + unit.Index);
            game.Ended += outcome => log.Add("ended " + outcome);
            return log;
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsCommanderTests
    {
        private static readonly string[] _open =
        {
            ".....",
            ".....",
            ".....",
        };

        private static readonly TacticsCell _cell00 = new TacticsCell(0, 0);
        private static readonly TacticsCell _cell01 = new TacticsCell(0, 1);
        private static readonly TacticsCell _cell21 = new TacticsCell(2, 1);
        private static readonly TacticsCell _cell31 = new TacticsCell(3, 1);
        private static readonly TacticsCell _cell32 = new TacticsCell(3, 2);
        private static readonly TacticsCell _cell40 = new TacticsCell(4, 0);
        private static readonly TacticsCell _cell41 = new TacticsCell(4, 1);
        private static readonly TacticsCell _cell42 = new TacticsCell(4, 2);

        private static readonly string[] _selectMoveAttackEndTurnLog =
        {
            "mode ChooseMove",
            "range 9",
            "cursor (1, 1)",
            "cursor (2, 1)",
            "cursor (3, 1)",
            "cursor (4, 1)",
            "mode ChooseTarget",
            "range 4",
            "mode Browse",
            "range 11",
            "range 0",
        };

        // (0,1) の戦士の止まれるマス。(0,2) は味方が立つので通れるが止まれず、(4,1) は敵が立つ。
        private static readonly TacticsCell[] _fighterStops =
        {
            new TacticsCell(0, 0), new TacticsCell(1, 0), new TacticsCell(2, 0),
            new TacticsCell(0, 1), new TacticsCell(1, 1), new TacticsCell(2, 1), new TacticsCell(3, 1),
            new TacticsCell(1, 2), new TacticsCell(2, 2),
        };

        private static readonly TacticsCell[] _reachFrom21 =
        {
            new TacticsCell(2, 0),
            new TacticsCell(1, 1), new TacticsCell(3, 1),
            new TacticsCell(2, 2),
        };

        // (4,1) の戦士が 3 マスまで動いて 1 マス先を打てるところ。(1,0)・(1,2) へは動けず (0,1) は自軍が塞ぐので、(0,0) と (0,2) は打てない。
        private static readonly TacticsCell[] _enemyThreat =
        {
            new TacticsCell(1, 0), new TacticsCell(2, 0), new TacticsCell(3, 0), new TacticsCell(4, 0),
            new TacticsCell(0, 1), new TacticsCell(1, 1), new TacticsCell(2, 1), new TacticsCell(3, 1), new TacticsCell(4, 1),
            new TacticsCell(1, 2), new TacticsCell(2, 2), new TacticsCell(3, 2), new TacticsCell(4, 2),
        };

        // (4,1) の弓兵を壁で囲み、動けなくする。
        private static readonly string[] _walledIn =
        {
            "....#",
            "...#.",
            "....#",
        };

        // 射程 2 だけの弓兵は、足元と隣を打てない。壁のマスも届くマスには数える。
        private static readonly TacticsCell[] _archerThreatInPlace =
        {
            new TacticsCell(3, 0),
            new TacticsCell(2, 1),
            new TacticsCell(3, 2),
        };

        private static readonly string[] _hoverLog =
        {
            "cursor (1, 1)",
            "cursor (2, 1)",
            "cursor (3, 1)",
            "cursor (4, 1)",
            "range 13",
            "cursor (3, 1)",
            "range 0",
        };

        private static readonly string[] _edgeLog =
        {
            "cursor (0, 0)",
            "cursor (1, 0)",
            "cursor (2, 0)",
            "cursor (3, 0)",
            "cursor (4, 0)",
            "cursor (4, 1)",
            "cursor (4, 2)",
            "cursor (3, 2)",
        };

        private static readonly string[] _waitEndsThePhaseLog =
        {
            "mode ChooseMove",
            "range 10",
            "mode ChooseTarget",
            "range 3",
            "mode Browse",
            "range 0",
        };

        private static readonly string[] _wonLog =
        {
            "mode ChooseMove",
            "range 9",
            "cursor (2, 1)",
            "mode ChooseTarget",
            "range 4",
            "mode Browse",
            "range 0",
        };

        [Test]
        public void OneUnitIsSelectedMovedAndAttacksThenTheTurnEnds()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            var log = Record(commander);
            var fighter = game.Units[0];
            var enemy = game.Units[2];

            Assert.That(commander.Cursor, Is.EqualTo(_cell01), "the cursor starts on the first player");
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));

            // 選ぶ
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseMove));
            Assert.That(commander.Selected, Is.SameAs(fighter));
            Assert.That(commander.Range, Is.EqualTo(_fighterStops));

            // 敵の隣へ動く
            Press(commander, TacticsCommand.Move(1, 0), 3);
            Assert.That(commander.Cursor, Is.EqualTo(_cell31));
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);
            Assert.That(fighter.Cell, Is.EqualTo(_cell31));
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseTarget));
            Assert.That(commander.Targets, Is.EqualTo(new[] { enemy }));
            Assert.That(commander.Cursor, Is.EqualTo(_cell41), "the cursor jumps to the first target");

            // 攻撃する
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);
            Assert.That(enemy.Health.Current, Is.EqualTo(15), "20 - (8 - 3)");
            Assert.That(fighter.HasActed, Is.True);
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Selected, Is.Null);
            Assert.That(commander.Range, Has.Count.EqualTo(11), "the cursor rests on the enemy, so its threat shows");

            // ターンを終える
            Assert.That(commander.Handle(TacticsCommand.EndTurn), Is.True);
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Enemy));
            Assert.That(commander.Range, Is.Empty);
            Assert.That(log, Is.EqualTo(_selectMoveAttackEndTurnLog));
        }

        [Test]
        public void ConfirmingTheUnitsOwnCellWaits()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            var fighter = game.Units[0];
            commander.Handle(TacticsCommand.Confirm);
            Press(commander, TacticsCommand.Move(1, 0), 2);
            commander.Handle(TacticsCommand.Confirm);

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseTarget));
            Assert.That(commander.Targets, Is.Empty, "the enemy is 2 cells away");
            Assert.That(commander.Cursor, Is.EqualTo(_cell21), "with no target the cursor stays on the unit");
            Assert.That(commander.Range, Is.EqualTo(_reachFrom21));

            commander.Handle(TacticsCommand.Move(0, -1));
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False, "an empty cell is neither a target nor the unit");
            Assert.That(fighter.HasActed, Is.False);

            commander.Handle(TacticsCommand.Move(0, 1));
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);

            Assert.That(fighter.HasActed, Is.True);
            Assert.That(fighter.Cell, Is.EqualTo(_cell21));
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False, "a unit that has acted cannot be selected again");
        }

        [Test]
        public void CancellingTheTargetTakesTheMoveBackAndCancellingAgainReturnsToBrowse()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            var fighter = game.Units[0];
            commander.Handle(TacticsCommand.Confirm);
            Press(commander, TacticsCommand.Move(1, 0), 3);
            commander.Handle(TacticsCommand.Confirm);

            Assert.That(commander.Handle(TacticsCommand.Cancel), Is.True);

            Assert.That(fighter.Cell, Is.EqualTo(_cell01));
            Assert.That(fighter.HasMoved, Is.False);
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseMove));
            Assert.That(commander.Selected, Is.SameAs(fighter));
            Assert.That(commander.Cursor, Is.EqualTo(_cell01));
            Assert.That(commander.Targets, Is.Empty);
            Assert.That(commander.Range, Is.EqualTo(_fighterStops));

            Assert.That(commander.Handle(TacticsCommand.Cancel), Is.True);

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Selected, Is.Null);
            Assert.That(commander.Range, Is.Empty);
            Assert.That(commander.Handle(TacticsCommand.Cancel), Is.False, "nothing is left to cancel");
        }

        [Test]
        public void CancellingTheMoveBringsTheCursorBackToTheUnit()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            commander.Handle(TacticsCommand.Confirm);
            Press(commander, TacticsCommand.Move(1, 0), 2);

            Assert.That(commander.Handle(TacticsCommand.Cancel), Is.True);

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Cursor, Is.EqualTo(_cell01));
            Assert.That(game.Units[0].HasMoved, Is.False);
        }

        [Test]
        public void ConfirmsOutsideTheRulesChangeNothing()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            var log = Record(commander);

            commander.Handle(TacticsCommand.Move(0, -1));
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False, "no unit stands at (0,0)");
            Press(commander, TacticsCommand.Move(1, 0), 4);
            commander.Handle(TacticsCommand.Move(0, 1));
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False, "an enemy cannot be selected");
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));

            Press(commander, TacticsCommand.Move(-1, 0), 4);
            commander.Handle(TacticsCommand.Confirm);
            Press(commander, TacticsCommand.Move(1, 0), 4);
            commander.Handle(TacticsCommand.Move(0, -1));
            log.Clear();

            Assert.That(commander.Cursor, Is.EqualTo(_cell40));
            Assert.That(commander.InRange(_cell40), Is.False);
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False, "(4,0) is 5 steps away, but the fighter moves 3");
            Assert.That(commander.Handle(TacticsCommand.EndTurn), Is.False, "the turn does not end while a unit is chosen");

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseMove));
            Assert.That(game.Units[0].Cell, Is.EqualTo(_cell01));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void HoveringAnEnemyShowsItsThreat()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            var log = Record(commander);

            Press(commander, TacticsCommand.Move(1, 0), 4);

            Assert.That(commander.Cursor, Is.EqualTo(_cell41));
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Range, Is.EqualTo(_enemyThreat));
            Assert.That(commander.InRange(_cell00), Is.False);

            commander.Handle(TacticsCommand.Move(-1, 0));

            Assert.That(commander.Range, Is.Empty);
            Assert.That(log, Is.EqualTo(_hoverLog));
        }

        [Test]
        public void AThreatLeavesOutCellsBelowTheMinimumRange()
        {
            var game = Start(Build(_walledIn, null, Player(FighterId, 0, 1), Enemy(ArcherId, 4, 1)));
            var commander = new TacticsCommander(game);

            Press(commander, TacticsCommand.Move(1, 0), 4);

            Assert.That(commander.Cursor, Is.EqualTo(_cell41));
            Assert.That(commander.Range, Is.EqualTo(_archerThreatInPlace));
            Assert.That(commander.InRange(_cell41), Is.False, "the archer never shoots its own cell");
        }

        [Test]
        public void TheCursorStaysOnTheBoard()
        {
            var game = Start(TwoFightersAgainstOne());
            var commander = new TacticsCommander(game);
            var log = Record(commander);

            Assert.That(commander.Handle(TacticsCommand.Move(-1, 0)), Is.False, "(0,1) is on the left edge");
            Assert.That(commander.Handle(TacticsCommand.Move(0, -1)), Is.True);
            Assert.That(commander.Handle(TacticsCommand.Move(0, -1)), Is.False, "(0,0) is on the top edge");
            Assert.That(commander.Handle(TacticsCommand.Move(-1, -1)), Is.False, "the corner");

            Press(commander, TacticsCommand.Move(1, 0), 10);
            Press(commander, TacticsCommand.Move(0, 1), 10);

            Assert.That(commander.Cursor, Is.EqualTo(_cell42));
            Assert.That(commander.Handle(TacticsCommand.Move(1, 1)), Is.False, "the bottom right corner");
            Assert.That(commander.Handle(TacticsCommand.Move(-1, 1)), Is.True, "only the part along the edge is dropped");
            Assert.That(commander.Cursor, Is.EqualTo(_cell32));
            Assert.That(log.FindAll(line => line.StartsWith("cursor", StringComparison.Ordinal)), Is.EqualTo(_edgeLog));
        }

        [Test]
        public void AMoveOfMoreThanOneCellIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TacticsCommand.Move(2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => TacticsCommand.Move(0, -2));
        }

        [Test]
        public void NothingIsTakenInTheEnemyPhase()
        {
            var game = Start(Build(_open, null, Player(FighterId, 0, 1), Enemy(FighterId, 4, 1)));
            var commander = new TacticsCommander(game);
            var log = Record(commander);
            commander.Handle(TacticsCommand.Confirm);
            commander.Handle(TacticsCommand.Confirm);

            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True, "waiting with the only player ends the phase by itself");

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Enemy));
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Selected, Is.Null);
            Assert.That(log, Is.EqualTo(_waitEndsThePhaseLog));
            log.Clear();

            Assert.That(commander.IsAccepting, Is.False);
            Assert.That(commander.Handle(TacticsCommand.Move(1, 0)), Is.False);
            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False);
            Assert.That(commander.Handle(TacticsCommand.Cancel), Is.False);
            Assert.That(commander.Handle(TacticsCommand.EndTurn), Is.False);
            Assert.That(commander.Cursor, Is.EqualTo(_cell01));
            Assert.That(log, Is.Empty);

            game.StepEnemy();

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(commander.Handle(TacticsCommand.Move(1, 0)), Is.True, "the next player phase takes commands again");
        }

        [Test]
        public void NothingIsTakenAfterTheGameIsWon()
        {
            var game = Start(Build(_open, null, Player(FighterId, 1, 1), Player(FighterId, 0, 2), Enemy(WeakId, 2, 1)));
            var commander = new TacticsCommander(game);
            var log = Record(commander);
            commander.Handle(TacticsCommand.Confirm);
            commander.Handle(TacticsCommand.Confirm);

            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);

            Assert.That(game.Outcome, Is.EqualTo(TacticsOutcome.Won));
            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(commander.Range, Is.Empty);
            Assert.That(log, Is.EqualTo(_wonLog));
            Assert.That(commander.Handle(TacticsCommand.Move(-1, 0)), Is.False);
            Assert.That(commander.Handle(TacticsCommand.EndTurn), Is.False);
        }

        [Test]
        public void NothingIsTakenBeforeTheGameStarts()
        {
            var game = new TacticsGame(TwoFightersAgainstOne(), new TacticsTestPlanner());
            var commander = new TacticsCommander(game);

            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.False);

            game.Start();

            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);
            Assert.Throws<ArgumentNullException>(() => new TacticsCommander(null));
        }

        [Test]
        public void AUnitMovedOutsideTheCommanderGoesStraightToChoosingATarget()
        {
            var game = Start(TwoFightersAgainstOne());
            game.Move(game.Units[0], _cell31, out _);
            var commander = new TacticsCommander(game);

            Assert.That(commander.Handle(TacticsCommand.Confirm), Is.True);

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseTarget));
            Assert.That(commander.Cursor, Is.EqualTo(_cell41));
        }

        private static TacticsContent TwoFightersAgainstOne()
        {
            return Build(_open, null, Player(FighterId, 0, 1), Player(FighterId, 0, 2), Enemy(FighterId, 4, 1));
        }

        private static void Press(TacticsCommander commander, TacticsCommand command, int times)
        {
            for (var i = 0; i < times; i++)
            {
                commander.Handle(command);
            }
        }

        private static List<string> Record(TacticsCommander commander)
        {
            var log = new List<string>();
            commander.CursorMoved += cell => log.Add("cursor " + cell);
            commander.ModeChanged += mode => log.Add("mode " + mode);
            commander.RangeChanged += range => log.Add("range " + range.Count);
            return log;
        }
    }
}

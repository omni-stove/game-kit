using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class BattleMoveTests
    {
        // 9 列目に、下の 4 行を残して岩の壁がある 24x14 のマップ。左上から右へ行くには壁の下を回る。
        private static readonly string[] _walled = WalledRows();

        private static readonly Cell _walledBlueBase = new Cell(0, 10);
        private static readonly Cell _walledRedBase = new Cell(20, 0);
        private static readonly Cell _openBlueBase = new Cell(0, 0);
        private static readonly Cell _openRedBase = new Cell(17, 0);
        private static readonly float[] _lineYs = { 4f, 5f, 6f, 7f };
        private static readonly float[] _columnXs = { 11f, 12f, 13f, 14f };

        [Test]
        public void TwentyUnitsGoAroundAWallAndGatherAtTheGoal()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, _walled, _walledBlueBase, _walledRedBase);
            var squad = new List<Unit>();
            for (var y = 2; y <= 5; y++)
            {
                for (var x = 1; x <= 5; x++)
                {
                    squad.Add(Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, x + 0.5f, y + 0.5f));
                }
            }

            var goal = new Vector2(15.5f, 5.5f);
            Battlefield.Issue(game, squad, BattleOrders.Move(goal));
            var events = Battlefield.RunUntilIdle(game, squad, 1200);

            var ids = squad.Select(unit => unit.Id).ToHashSet();
            Assert.That(squad.All(unit => unit.CurrentOrder == null), Is.True, "everyone finished the move");
            Assert.That(events.Count(e => e.Kind == MatchEventKind.OrderDone && ids.Contains(e.EntityId)), Is.EqualTo(20));
            Assert.That(events.Where(e => e.Kind == MatchEventKind.OrderFailed), Is.Empty);
            foreach (var unit in squad)
            {
                Assert.That(unit.Position.X, Is.GreaterThan(10f), "unit " + unit.Id + " went around the wall");
                Assert.That(Vector2.Distance(unit.Position, goal), Is.LessThanOrEqualTo(4.5f), "unit " + unit.Id + " gathered at the goal");
                Assert.That(game.IsOpen(Cell.Containing(unit.Position)), Is.True, "unit " + unit.Id + " stands on open ground");
            }

            AssertNoOverlap(squad);
        }

        [TestCase(FormationSpec.LineId)]
        [TestCase(FormationSpec.ColumnId)]
        public void TheFormationFromTheDataLaysOutTheSquad(string formationId)
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var squad = new List<Unit>();
            for (var i = 0; i < 4; i++)
            {
                squad.Add(formationId == FormationSpec.LineId
                    ? Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 2.5f, 3.5f + i)
                    : Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 1.5f + i, 5.5f));
            }

            Battlefield.Issue(game, squad, BattleOrders.Move(new Vector2(12.5f, 5.5f), formationId));
            Battlefield.RunUntilIdle(game, squad, 600);

            Assert.That(squad.All(unit => unit.CurrentOrder == null), Is.True);
            if (formationId == FormationSpec.LineId)
            {
                Assert.That(squad.Select(unit => unit.Position.X), Is.All.EqualTo(12.5f).Within(0.15f), "side by side across the way");
                Assert.That(squad.Select(unit => unit.Position.Y).OrderBy(y => y), Is.EqualTo(_lineYs).Within(0.15f));
            }
            else
            {
                Assert.That(squad.Select(unit => unit.Position.Y), Is.All.EqualTo(5.5f).Within(0.15f), "one behind another along the way");
                Assert.That(squad.Select(unit => unit.Position.X).OrderBy(x => x), Is.EqualTo(_columnXs).Within(0.15f));
            }
        }

        [Test]
        public void TheSpacingComesFromTheData()
        {
            var wide = new MovementSpec(formations: FormationSpec.Create(new[] { new FormationSpec("wide", shape: FormationShape.Line, spacing: 2f) }), defaultFormationId: "wide");
            var battle = new Battle(wide, Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var squad = new[]
            {
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 2.5f, 4.5f),
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 2.5f, 6.5f),
            };

            Battlefield.Issue(game, squad, BattleOrders.Move(new Vector2(12.5f, 5.5f)));
            Battlefield.RunUntilIdle(game, squad, 600);

            Assert.That(Vector2.Distance(squad[0].Position, squad[1].Position), Is.EqualTo(2f).Within(0.2f));
        }

        [Test]
        public void AQueuedMoveRunsAfterTheFirstOne()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 5.5f);
            var first = new Vector2(8.5f, 5.5f);
            var second = new Vector2(8.5f, 8.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(first));
            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(second), queued: true);
            game.Step();
            Assert.That(soldier.Orders, Has.Count.EqualTo(2));

            Vector2? whenFirstDone = null;
            for (var tick = 0; tick < 400 && soldier.CurrentOrder != null; tick++)
            {
                game.Step();
                if (whenFirstDone == null && soldier.Orders.Count == 1)
                {
                    whenFirstDone = soldier.Position;
                }
            }

            Assert.That(whenFirstDone, Is.Not.Null);
            Assert.That(Vector2.Distance(whenFirstDone.Value, first), Is.LessThanOrEqualTo(MovementSpec.DefaultArriveDistance + 0.01f));
            Assert.That(Vector2.Distance(soldier.Position, second), Is.LessThanOrEqualTo(MovementSpec.DefaultArriveDistance + 0.01f));
        }

        [Test]
        public void StopEndsTheMoveWhereTheUnitStands()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 5.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(new Vector2(15.5f, 5.5f)));
            Battlefield.Run(game, 10);
            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Stop());
            game.Step();
            var stopped = soldier.Position;
            Battlefield.Run(game, 20);

            Assert.That(soldier.Orders, Is.Empty);
            Assert.That(soldier.Position, Is.EqualTo(stopped));
            Assert.That(stopped.X, Is.GreaterThan(3.5f).And.LessThan(15f));
        }

        [Test]
        public void PatrolGoesBackAndForthUntilReplaced()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 5.5f);
            var home = soldier.Position;
            var away = new Vector2(10.5f, 5.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Patrol(away));
            var reachedAway = false;
            var cameBack = false;
            for (var tick = 0; tick < 400; tick++)
            {
                game.Step();
                reachedAway |= Vector2.Distance(soldier.Position, away) <= 0.15f;
                cameBack |= reachedAway && Vector2.Distance(soldier.Position, home) <= 0.15f;
            }

            Assert.That(reachedAway, Is.True);
            Assert.That(cameBack, Is.True);
            Assert.That(soldier.CurrentOrder?.KindId, Is.EqualTo(BattleOrders.PatrolId));
        }

        [Test]
        public void AMoveToAnUnreachablePlaceFails()
        {
            // 10 列目を水で塞ぎ、右の半分へは行けなくする。
            var rows = Enumerable.Repeat(new string('.', 10) + "~" + new string('.', 9), 10).ToArray();
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, rows, _openBlueBase, _openRedBase);
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 5.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(new Vector2(15.5f, 5.5f)));
            var events = Battlefield.RunUntilIdle(game, new[] { soldier }, 600);

            Assert.That(events.Select(e => (e.Kind, e.EntityId)), Does.Contain((MatchEventKind.OrderFailed, soldier.Id)));
            Assert.That(soldier.Position.X, Is.LessThan(10f));
        }

        [Test]
        public void AMoveOutsideTheMapOrWithAnUnknownFormationIsRefused()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 5.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(new Vector2(50f, 5f)));
            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(new Vector2(5f, 5f), "wedge"));
            game.Step();

            Assert.That(
                game.Events.Where(e => e.Tick == game.Tick).Select(e => (e.Kind, e.EntityId, e.TypeId)),
                Is.EqualTo(new[] { (MatchEventKind.OrderRefused, soldier.Id, BattleOrders.MoveId), (MatchEventKind.OrderRefused, soldier.Id, BattleOrders.MoveId) }));
        }

        [Test]
        public void ABattleServesOneMatch()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var first = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);
            var second = Battlefield.NewGame(new Battle(), Battlefield.Rows(20, 10), _openBlueBase, _openRedBase);

            first.Step();

            Assert.Throws<InvalidOperationException>(() => battle.Sync(second));
        }

        [Test]
        public void TheSameSeedAndCommandsMoveTheSameWay()
        {
            var first = PlayWalled();
            var second = PlayWalled();

            Assert.That(second, Is.EqualTo(first));
        }

        private static void AssertNoOverlap(List<Unit> units)
        {
            for (var i = 0; i < units.Count; i++)
            {
                for (var j = i + 1; j < units.Count; j++)
                {
                    var least = units[i].Spec.Radius + units[j].Spec.Radius - 0.05f;
                    Assert.That(
                        Vector2.Distance(units[i].Position, units[j].Position),
                        Is.GreaterThanOrEqualTo(least),
                        "units " + units[i].Id + " and " + units[j].Id + " overlap");
                }
            }
        }

        private static string PlayWalled()
        {
            var battle = new Battle(combat: Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, _walled, _walledBlueBase, _walledRedBase);
            var squad = new List<Unit>();
            for (var x = 1; x <= 6; x++)
            {
                squad.Add(Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, x + 0.5f, 3.5f));
            }

            Battlefield.Issue(game, squad, BattleOrders.Move(new Vector2(15.5f, 5.5f)));
            Battlefield.Run(game, 120);
            return string.Join(" ", squad.Select(unit => unit.Position.X.ToString("R", CultureInfo.InvariantCulture)
                + "," + unit.Position.Y.ToString("R", CultureInfo.InvariantCulture)));
        }

        private static string[] WalledRows()
        {
            var rows = new string[14];
            for (var y = 0; y < rows.Length; y++)
            {
                rows[y] = y < 10 ? new string('.', 9) + "#" + new string('.', 14) : new string('.', 24);
            }

            return rows;
        }
    }
}

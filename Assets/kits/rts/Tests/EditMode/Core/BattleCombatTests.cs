using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class BattleCombatTests
    {
        // 4 列目の 1〜3 行に岩がある 12x6 のマップ。岩は視線を切る。
        private static readonly string[] _rocky =
        {
            "............",
            "...#........",
            "...#........",
            "...#........",
            "............",
            "............",
        };

        [Test]
        public void AttackMoveFightsTheEnemyOnTheWayAndThenGoesOn()
        {
            var game = Battlefield.NewGame(new Battle(), Battlefield.Rows(30, 5), new Cell(0, 0), new Cell(27, 0));
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 3.5f);
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 10.5f, 2.5f);
            var goal = new Vector2(16.5f, 3.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.AttackMove(goal));
            var events = Battlefield.RunUntilIdle(game, new[] { soldier }, 1000);

            Assert.That(events.Select(e => (e.Kind, e.EntityId)), Does.Contain((MatchEventKind.UnitDestroyed, worker.Id)));
            Assert.That(events.Select(e => (e.Kind, e.EntityId, e.TypeId)), Does.Contain((MatchEventKind.OrderDone, soldier.Id, BattleOrders.AttackMoveId)));
            Assert.That(worker.Alive, Is.False);
            Assert.That(Vector2.Distance(soldier.Position, goal), Is.LessThanOrEqualTo(MovementSpec.DefaultArriveDistance + 0.01f));
        }

        [Test]
        public void APlainMovePassesTheEnemyWithoutShooting()
        {
            var battle = new Battle();
            var game = Battlefield.NewGame(battle, Battlefield.Rows(30, 5), new Cell(0, 0), new Cell(27, 0));
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 3.5f);
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 10.5f, 2.5f);
            var shotsBySoldier = 0;

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Move(new Vector2(16.5f, 3.5f)));
            for (var tick = 0; tick < 1000 && soldier.CurrentOrder != null; tick++)
            {
                game.Step();
                shotsBySoldier += battle.Shots.Count(shot => shot.AttackerId == soldier.Id);
                battle.ClearShots();
            }

            Assert.That(soldier.CurrentOrder, Is.Null);
            Assert.That(shotsBySoldier, Is.Zero);
            Assert.That(worker.Health, Is.EqualTo(worker.Spec.MaxHealth));
        }

        [TestCase(0.75f, 6)]
        [TestCase(2f, 16)]
        [TestCase(0f, 0)]
        public void TheArmorMultiplierScalesTheDamage(float againstHeavy, int expected)
        {
            var combat = new CombatSpec(units: CombatSpec.CreateUnits(new[]
            {
                CombatSpec.DefaultUnits.Find(UnitSpec.WorkerId),
                new CombatantSpec(
                    UnitSpec.SoldierId,
                    ArmorSpec.HeavyId,
                    6f,
                    new WeaponSpec(4f, 1f, 8, TargetPickers.NearestId, new Dictionary<string, float> { { ArmorSpec.HeavyId, againstHeavy } })),
            }));
            var battle = new Battle(combat: combat);
            var game = Battlefield.NewGame(battle, Battlefield.Rows(16, 6), new Cell(0, 0), new Cell(13, 3));
            var first = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 1.5f);
            var second = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 3.5f);
            var lightTarget = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 7.5f, 1.5f);
            var heavyTarget = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 7.5f, 3.5f);

            Battlefield.Issue(game, new[] { first }, BattleOrders.Attack(lightTarget.Id));
            Battlefield.Issue(game, new[] { second }, BattleOrders.Attack(heavyTarget.Id));
            game.Step();

            Assert.That(battle.Shots, Does.Contain(new Shot(1, first.Id, lightTarget.Id, 8)), "light armor takes the plain damage");
            Assert.That(battle.Shots, Does.Contain(new Shot(1, second.Id, heavyTarget.Id, expected)));
            Assert.That(lightTarget.Health, Is.EqualTo(lightTarget.Spec.MaxHealth - 8));
            Assert.That(heavyTarget.Health, Is.EqualTo(heavyTarget.Spec.MaxHealth - expected));
        }

        [Test]
        public void AttackingWaitsForTheCooldown()
        {
            var battle = new Battle();
            var game = Battlefield.NewGame(battle, Battlefield.Rows(16, 6), new Cell(0, 0), new Cell(13, 3));
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 1.5f);
            var target = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 7.5f, 1.5f);
            var shotTicks = new List<int>();

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Attack(target.Id));
            for (var tick = 0; tick < 45; tick++)
            {
                game.Step();
                shotTicks.AddRange(battle.Shots.Where(shot => shot.AttackerId == soldier.Id).Select(shot => shot.Tick));
                battle.ClearShots();
            }

            var interval = CombatSpec.Default.ForUnit(UnitSpec.SoldierId).Weapon.CooldownTicks(RulesSpec.DefaultTicksPerSecond);
            Assert.That(shotTicks, Is.EqualTo(new[] { 1, 1 + interval, 1 + (2 * interval) }));
        }

        [Test]
        public void AnAttackOnAnEnemyInTheFogIsRefusedAndIdleUnitsDoNotShootIntoIt()
        {
            var battle = new Battle(combat: new CombatSpec(buildings: Battlefield.Blind()));
            var game = Battlefield.NewGame(battle, _rocky, new Cell(9, 3), new Cell(9, 0));
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 2.5f, 2.5f);
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 4.5f, 2.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Attack(worker.Id));
            game.Step();

            Assert.That(game.Events.Select(e => (e.Kind, e.EntityId)), Does.Contain((MatchEventKind.OrderRefused, soldier.Id)));
            Assert.That(battle.CanSee(FactionSpec.BlueId, worker.Id), Is.False);
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, new Cell(4, 2)), Is.EqualTo(CrowdVisibility.Unseen));

            var shots = 0;
            for (var tick = 0; tick < 40; tick++)
            {
                game.Step();
                shots += battle.Shots.Count(shot => shot.AttackerId == soldier.Id);
                battle.ClearShots();
            }

            Assert.That(shots, Is.Zero, "the soldier is in range but cannot see past the rock");
            Assert.That(worker.Health, Is.EqualTo(worker.Spec.MaxHealth));

            worker.Position = new Vector2(2.5f, 4.5f);
            game.Step();

            Assert.That(battle.CanSee(FactionSpec.BlueId, worker.Id), Is.True);
            Assert.That(battle.Shots.Select(shot => (shot.AttackerId, shot.TargetId)), Does.Contain((soldier.Id, worker.Id)), "once in sight, the idle soldier shoots");
        }

        [Test]
        public void AnAttackOnAnEnemyThatSlipsIntoTheFogGivesUpAtTheLastSeenPlace()
        {
            var battle = new Battle(combat: new CombatSpec(buildings: Battlefield.Blind()));
            var game = Battlefield.NewGame(battle, Battlefield.Rows(30, 6), new Cell(0, 0), new Cell(27, 0));
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.BlueId, 4.5f, 4.5f);
            var target = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 7.5f, 4.5f);

            Battlefield.Issue(game, new[] { worker }, BattleOrders.Attack(target.Id));
            game.Step();
            target.Position = new Vector2(22.5f, 4.5f);
            var events = Battlefield.RunUntilIdle(game, new[] { worker }, 600);

            Assert.That(events.Select(e => (e.Kind, e.EntityId, e.TypeId)), Does.Contain((MatchEventKind.OrderFailed, worker.Id, BattleOrders.AttackId)));
            Assert.That(worker.Position.X, Is.LessThan(12f), "it went to where it last saw the target, not after it");
        }

        [Test]
        public void HoldFightsWithinTheLeashAndReturnsToItsPost()
        {
            var game = Battlefield.NewGame(new Battle(), Battlefield.Rows(20, 8), new Cell(0, 5), new Cell(17, 5));
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 3.5f);
            var post = soldier.Position;
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 8.5f, 3.5f);
            var farthest = 0f;

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Hold());
            for (var tick = 0; tick < 300; tick++)
            {
                game.Step();
                farthest = Math.Max(farthest, Vector2.Distance(soldier.Position, post));
            }

            Assert.That(worker.Alive, Is.False);
            Assert.That(farthest, Is.GreaterThan(0.2f), "it stepped out to bring the worker into range");
            Assert.That(farthest, Is.LessThanOrEqualTo(CombatSpec.DefaultGuardLeash));
            Assert.That(Vector2.Distance(soldier.Position, post), Is.LessThanOrEqualTo(MovementSpec.DefaultArriveDistance + 0.01f));
            Assert.That(soldier.CurrentOrder?.KindId, Is.EqualTo(BattleOrders.HoldId));
        }

        [Test]
        public void HoldWithoutALeashDoesNotMove()
        {
            var battle = new Battle(combat: new CombatSpec(guardLeash: 0f));
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 8), new Cell(0, 5), new Cell(17, 5));
            var soldier = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 3.5f, 3.5f);
            var post = soldier.Position;
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 8.5f, 3.5f);

            Battlefield.Issue(game, new[] { soldier }, BattleOrders.Hold());
            Battlefield.Run(game, 100);

            Assert.That(soldier.Position, Is.EqualTo(post));
            Assert.That(worker.Health, Is.EqualTo(worker.Spec.MaxHealth), "the worker stays out of the weapon's range");
        }

        [Test]
        public void AnIdleUnitShootsBackAtWhoeverHitIt()
        {
            var battle = new Battle();
            var game = Battlefield.NewGame(battle, Battlefield.Rows(16, 8), new Cell(0, 0), new Cell(13, 5));
            var worker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.BlueId, 6.5f, 3.5f);
            var near = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 6.5f, 2.85f);
            var attacker = Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.RedId, 7.15f, 3.5f);

            Battlefield.Issue(game, new[] { attacker }, BattleOrders.Attack(worker.Id));
            game.Step();

            Assert.That(battle.LastAttackerOf(attacker.Id), Is.EqualTo(worker.Id));
            Assert.That(battle.Shots.Where(shot => shot.AttackerId == worker.Id).Select(shot => shot.TargetId), Is.EqualTo(new[] { attacker.Id }));
            Assert.That(near.Health, Is.EqualTo(near.Spec.MaxHealth));
        }

        [Test]
        public void AttackMoveAcrossAWideFrontIsTheSameEveryRun()
        {
            var first = Skirmish(3);
            var second = Skirmish(3);

            Assert.That(second, Is.EqualTo(first));
        }

        private static string Skirmish(int seed)
        {
            var battle = new Battle();
            var game = Battlefield.NewGame(battle, Battlefield.Rows(24, 10), new Cell(0, 0), new Cell(21, 7), seed);
            var blue = new List<Unit>();
            var red = new List<Unit>();
            for (var i = 0; i < 4; i++)
            {
                blue.Add(Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 3.5f + i));
                red.Add(Battlefield.Spawn(game, i % 2 == 0 ? UnitSpec.SoldierId : UnitSpec.WorkerId, FactionSpec.RedId, 14.5f, 3.5f + i));
            }

            Battlefield.Issue(game, blue, BattleOrders.AttackMove(new Vector2(18.5f, 5.5f), FormationSpec.LineId));
            Battlefield.Issue(game, red, BattleOrders.AttackMove(new Vector2(6.5f, 5.5f)));
            var events = Battlefield.Run(game, 300);
            return string.Join(" ", blue.Concat(red).Select(unit => unit.Id + ":" + unit.Health + "@" + unit.Position))
                + " | " + string.Join(" ", events.Select(e => e.Tick + ":" + e.Kind + ":" + e.EntityId));
        }
    }
}

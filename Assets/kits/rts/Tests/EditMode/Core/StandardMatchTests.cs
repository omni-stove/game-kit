using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class StandardMatchTests
    {
        [Test]
        public void TheMatchTakesBattleAndEconomyOrders()
        {
            var match = Skirmish.NewMatch();
            var orders = match.Game.Setup.Orders;

            foreach (var id in new[]
            {
                BattleOrders.MoveId, BattleOrders.AttackId, BattleOrders.AttackMoveId, BattleOrders.HoldId, BattleOrders.PatrolId, BattleOrders.StopId,
                RtsEconomy.GatherKindId, RtsEconomy.BuildKindId,
            })
            {
                Assert.That(orders.Contains(id), Is.True, id);
            }

            Assert.That(match.Game.Setup.Systems, Is.EqualTo(new IMatchSystem[] { match.Battle, match.Economy }));
        }

        [Test]
        public void TheFogCanBeReadBeforeTheFirstTick()
        {
            var match = Skirmish.NewMatch();

            Assert.That(match.Game.Tick, Is.EqualTo(0));
            Assert.That(match.Battle.VisibilityAt(FactionSpec.BlueId, new Cell(4, 2)), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(match.Battle.VisibilityAt(FactionSpec.BlueId, new Cell(14, 6)), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(match.CanSee(FactionSpec.BlueId, Skirmish.RedSoldier), Is.True);
            Assert.That(match.CanSee(FactionSpec.BlueId, Skirmish.RedWorker), Is.False);
        }

        [Test]
        public void ArmedUnitsAndWorkersComeFromTheCombatAndEconomyData()
        {
            var match = Skirmish.NewMatch();
            match.Game.TryFindUnit(Skirmish.BlueWorkerA, out var worker);
            match.Game.TryFindUnit(Skirmish.BlueSoldier, out var soldier);

            Assert.That(match.IsWorker(worker), Is.True);
            Assert.That(match.IsWorker(soldier), Is.False);
            Assert.That(match.IsArmed(soldier), Is.True);
        }

        [Test]
        public void MissingOrBrokenMovementAndCombatFallBackToTheDefaults()
        {
            var problems = new List<string>();
            var content = Skirmish.NewContent();

            Assert.That(StandardMatch.ReadMovement(new ContentSource(null, "Rts/movement"), problems), Is.SameAs(MovementSpec.Default));
            Assert.That(StandardMatch.ReadMovement(new ContentSource("{ ", "Rts/movement"), problems), Is.SameAs(MovementSpec.Default));
            Assert.That(StandardMatch.ReadCombat(new ContentSource(null, "Rts/combat"), content, problems), Is.SameAs(CombatSpec.Default));
            Assert.That(StandardMatch.ReadCombat(new ContentSource(Json.Of("{ 'guardLeash': -1 }"), "Rts/combat"), content, problems), Is.SameAs(CombatSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(4));
        }

        [Test]
        public void ReadableMovementAndCombatAreUsed()
        {
            var problems = new List<string>();
            var content = Skirmish.NewContent();

            var movement = StandardMatch.ReadMovement(new ContentSource(Json.Of("{ 'arriveDistance': 0.3 }"), "Rts/movement"), problems);
            var combat = StandardMatch.ReadCombat(new ContentSource(Json.Of("{ 'guardLeash': 1 }"), "Rts/combat"), content, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(movement.ArriveDistance, Is.EqualTo(0.3f));
            Assert.That(combat.GuardLeash, Is.EqualTo(1f));
        }
    }
}

using System.Numerics;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class ContextOrdersTests
    {
        [Test]
        public void GroundMovesTheWholeSelectionAsOneGroup()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(
                match, FactionSpec.BlueId, new[] { Skirmish.BlueWorkerA, Skirmish.BlueWorkerB, Skirmish.BlueSoldier }, 0, new Vector2(10f, 2f));

            Assert.That(commands, Has.Count.EqualTo(1));
            Assert.That(commands[0].Order.KindId, Is.EqualTo(BattleOrders.MoveId));
            Assert.That(commands[0].Order.Target.Point, Is.EqualTo(new Vector2(10f, 2f)));
            Assert.That(commands[0].UnitIds, Is.EqualTo(new[] { Skirmish.BlueWorkerA, Skirmish.BlueWorkerB, Skirmish.BlueSoldier }));
            Assert.That(commands[0].Queued, Is.False);
        }

        [Test]
        public void ASiteSendsWorkersToGatherAndTheRestBeside()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(
                match, FactionSpec.BlueId, new[] { Skirmish.BlueWorkerA, Skirmish.BlueWorkerB, Skirmish.BlueSoldier }, Skirmish.SiteId, new Vector2(3.4f, 5.6f));

            Assert.That(commands, Has.Count.EqualTo(2));
            Assert.That(commands[0].Order.KindId, Is.EqualTo(RtsEconomy.GatherKindId));
            Assert.That(commands[0].Order.Target.EntityId, Is.EqualTo(Skirmish.SiteId));
            Assert.That(commands[0].UnitIds, Is.EqualTo(new[] { Skirmish.BlueWorkerA, Skirmish.BlueWorkerB }));
            Assert.That(commands[1].Order.KindId, Is.EqualTo(BattleOrders.MoveId));
            Assert.That(commands[1].Order.Target.Point, Is.EqualTo(Skirmish.SiteCell.Center));
            Assert.That(commands[1].UnitIds, Is.EqualTo(new[] { Skirmish.BlueSoldier }));
        }

        [Test]
        public void AnEnemyInSightIsAttackedByArmedUnits()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(match, FactionSpec.BlueId, new[] { Skirmish.BlueSoldier }, Skirmish.RedSoldier, new Vector2(8.5f, 4.5f));

            Assert.That(commands, Has.Count.EqualTo(1));
            Assert.That(commands[0].Order.KindId, Is.EqualTo(BattleOrders.AttackId));
            Assert.That(commands[0].Order.Target.EntityId, Is.EqualTo(Skirmish.RedSoldier));
        }

        [Test]
        public void AnEnemyBehindTheFogIsOnlyAPlaceToGo()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(match, FactionSpec.BlueId, new[] { Skirmish.BlueSoldier }, Skirmish.RedBaseId, new Vector2(14.5f, 6.5f));

            Assert.That(commands, Has.Count.EqualTo(1));
            Assert.That(commands[0].Order.KindId, Is.EqualTo(BattleOrders.MoveId));
            Assert.That(commands[0].Order.Target.Point, Is.EqualTo(new Vector2(14.5f, 6.5f)));
        }

        [Test]
        public void AFinishedBuildingOfYourOwnIsOnlyAPlaceToGo()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(match, FactionSpec.BlueId, new[] { Skirmish.BlueWorkerA }, Skirmish.BlueBaseId, new Vector2(1.5f, 1.5f));

            Assert.That(commands, Has.Count.EqualTo(1));
            Assert.That(commands[0].Order.KindId, Is.EqualTo(BattleOrders.MoveId));
        }

        [Test]
        public void UnitsOfAnotherFactionAreLeftOut()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(match, FactionSpec.BlueId, new[] { Skirmish.RedSoldier, 999 }, 0, new Vector2(2f, 2f));

            Assert.That(commands, Is.Empty);
        }

        [Test]
        public void AQueuedClickQueuesEveryCommand()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.For(
                match, FactionSpec.BlueId, new[] { Skirmish.BlueWorkerA, Skirmish.BlueSoldier }, Skirmish.SiteId, Skirmish.SiteCell.Center, queued: true);

            Assert.That(commands, Has.Count.EqualTo(2));
            Assert.That(commands[0].Queued && commands[1].Queued, Is.True);
        }

        [Test]
        public void TheIssuedCommandsAreAcceptedByTheMatch()
        {
            var match = Skirmish.NewMatch();
            foreach (var command in ContextOrders.For(
                match, FactionSpec.BlueId, new[] { Skirmish.BlueWorkerA, Skirmish.BlueSoldier }, Skirmish.SiteId, Skirmish.SiteCell.Center))
            {
                match.Game.Issue(command);
            }

            match.Game.Step();

            match.Game.TryFindUnit(Skirmish.BlueWorkerA, out var worker);
            match.Game.TryFindUnit(Skirmish.BlueSoldier, out var soldier);
            Assert.That(worker.CurrentOrder.KindId, Is.EqualTo(RtsEconomy.GatherKindId));
            Assert.That(soldier.CurrentOrder.KindId, Is.EqualTo(BattleOrders.MoveId));
        }

        [Test]
        public void BuildGoesToTheSelectedWorkersOnly()
        {
            var match = Skirmish.NewMatch();

            var commands = ContextOrders.Build(
                match, FactionSpec.BlueId, new[] { Skirmish.BlueWorkerA, Skirmish.BlueSoldier }, BuildingSpec.BarracksId, new Cell(6, 6));

            Assert.That(commands, Has.Count.EqualTo(1));
            Assert.That(commands[0].UnitIds, Is.EqualTo(new[] { Skirmish.BlueWorkerA }));
            Assert.That(commands[0].Order.KindId, Is.EqualTo(RtsEconomy.BuildKindId));
            Assert.That(commands[0].Order.TypeId, Is.EqualTo(BuildingSpec.BarracksId));
            Assert.That(Cell.Containing(commands[0].Order.Target.Point), Is.EqualTo(new Cell(6, 6)));
        }

        [Test]
        public void BuildWithoutAWorkerGivesNothing()
        {
            var match = Skirmish.NewMatch();

            Assert.That(
                ContextOrders.Build(match, FactionSpec.BlueId, new[] { Skirmish.BlueSoldier }, BuildingSpec.BarracksId, new Cell(6, 6)),
                Is.Empty);
        }
    }
}

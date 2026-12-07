using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class GameTests
    {
        private static readonly int[] _siteIds = { 1, 2, 3, 4 };
        private static readonly int[] _unitIds = { 6, 7, 8, 9, 11, 12, 13, 14 };
        private static readonly string[] _systemLog = { "a1", "b1", "a2", "b2" };

        [Test]
        public void TheMapStartsAreLaidOutByIdInMapOrder()
        {
            var game = NewGame(0);

            Assert.That(game.Tick, Is.Zero);
            Assert.That(game.Map.Id, Is.EqualTo(MapSpec.DefaultId));
            Assert.That(game.Sites.Select(site => site.Id), Is.EqualTo(_siteIds));
            Assert.That(game.Factions.Select(faction => faction.Id), Is.EqualTo(new[] { FactionSpec.BlueId, FactionSpec.RedId }));
            Assert.That(game.Buildings.Select(building => (building.Id, building.FactionId, building.TypeId)), Is.EqualTo(new[]
            {
                (5, FactionSpec.BlueId, BuildingSpec.HeadquartersId),
                (10, FactionSpec.RedId, BuildingSpec.HeadquartersId),
            }));
            Assert.That(game.Units.Select(unit => unit.Id), Is.EqualTo(_unitIds));
            Assert.That(game.Units[0].Position, Is.EqualTo(new Vector2(6.5f, 1.5f)));
            Assert.That(game.Units[0].Health, Is.EqualTo(40));
            Assert.That(game.Factions[0].StockOf(ResourceSpec.OreId), Is.EqualTo(RulesSpec.DefaultStartingOre));
            Assert.That(game.Sites[0].Remaining, Is.EqualTo(SiteSpec.DefaultAmount));
        }

        [Test]
        public void TheSameSeedAndCommandsGiveTheSameMatch()
        {
            var first = Play(7);
            var second = Play(7);

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void AnotherSeedGivesAnotherMatch()
        {
            Assert.That(Play(8), Is.Not.EqualTo(Play(7)));
        }

        [Test]
        public void ACommandTakesEffectAtTheHeadOfTheNextTick()
        {
            var game = NewGame(0);
            var worker = UnitsOf(game, FactionSpec.BlueId)[0];

            game.Issue(Wait(worker, 3));

            Assert.That(worker.Orders, Is.Empty);
            game.Step();
            Assert.That(worker.CurrentOrder.KindId, Is.EqualTo(WaitKind.KindId));
            Assert.That(worker.OrderTicks, Is.EqualTo(1));
        }

        [Test]
        public void AQueuedCommandRunsAfterTheCurrentOrderAndAPlainOneReplacesThem()
        {
            var game = NewGame(0);
            var worker = UnitsOf(game, FactionSpec.BlueId)[0];

            game.Issue(Wait(worker, 2));
            game.Issue(Wait(worker, 3, queued: true));
            game.Step();
            Assert.That(worker.Orders, Has.Count.EqualTo(2));

            game.Step();
            Assert.That(game.Events.Select(e => (e.Kind, e.EntityId, e.TypeId)), Does.Contain((MatchEventKind.OrderDone, worker.Id, WaitKind.KindId)));
            Assert.That(worker.Orders, Has.Count.EqualTo(1));
            Assert.That(worker.OrderTicks, Is.Zero, "the next order starts fresh");

            game.Issue(Wait(worker, 10));
            game.Issue(Wait(worker, 10, queued: true));
            game.Issue(Wait(worker, 1));
            game.Step();
            Assert.That(worker.Orders, Is.Empty, "the last plain command replaced the queue and finished in one tick");
        }

        [Test]
        public void AnOrderKindThatIsNotRegisteredIsRefusedWhenIssued()
        {
            var game = NewGame(0);
            var worker = UnitsOf(game, FactionSpec.BlueId)[0];

            var e = Assert.Throws<ArgumentException>(() => game.Issue(new Command(FactionSpec.BlueId, new[] { worker.Id }, new Order("build"))));
            Assert.That(e.Message, Does.Contain("'build'"));
        }

        [Test]
        public void AnOrderKindCannotBeRegisteredTwice()
        {
            var kinds = new OrderKinds().Register(new WaitKind());

            Assert.Throws<ArgumentException>(() => kinds.Register(new WaitKind()));
        }

        [Test]
        public void UnitsThatDoNotAcceptTheOrderAreReportedAndOthersFactionsUnitsAreSkipped()
        {
            var game = new Game(Content.Default, new MatchSetup(orders: new OrderKinds().Register(new OnlyKind(UnitSpec.SoldierId))));
            var blue = UnitsOf(game, FactionSpec.BlueId);
            var red = UnitsOf(game, FactionSpec.RedId);
            var worker = blue.First(unit => unit.TypeId == UnitSpec.WorkerId);
            var soldier = blue.First(unit => unit.TypeId == UnitSpec.SoldierId);

            game.Issue(new Command(FactionSpec.BlueId, new[] { worker.Id, soldier.Id, red[0].Id, 999 }, new Order(OnlyKind.KindId)));
            game.Step();

            Assert.That(game.Events.Select(e => (e.Kind, e.EntityId)), Is.EqualTo(new[]
            {
                (MatchEventKind.OrderRefused, worker.Id),
                (MatchEventKind.OrderDone, soldier.Id),
            }));
        }

        [Test]
        public void ADestroyedUnitLeavesTheListAtTheEndOfTheTick()
        {
            var game = NewGame(0);
            var soldier = UnitsOf(game, FactionSpec.BlueId).First(unit => unit.TypeId == UnitSpec.SoldierId);
            var target = UnitsOf(game, FactionSpec.RedId)[0];

            game.Issue(new Command(FactionSpec.BlueId, new[] { soldier.Id }, new Order(HitKind.KindId, OrderTarget.Entity(target.Id), "100")));
            game.Step();

            Assert.That(game.TryFindUnit(target.Id, out _), Is.False);
            Assert.That(game.Units, Does.Not.Contain(target));
            Assert.That(game.Events.Select(e => (e.Kind, e.EntityId)), Is.EqualTo(new[]
            {
                (MatchEventKind.UnitDestroyed, target.Id),
                (MatchEventKind.OrderDone, soldier.Id),
            }));
            Assert.That(game.Damage(target.Id, 1), Is.False);
        }

        [Test]
        public void AnEventOutsideATickIsKeptUntilTheTickAfterTheNext()
        {
            var game = NewGame(0);
            var target = UnitsOf(game, FactionSpec.RedId)[0];

            game.Step();
            game.Damage(target.Id, 1000);
            Assert.That(game.Events.Select(e => e.Kind), Is.EqualTo(new[] { MatchEventKind.UnitDestroyed }));

            game.Step();
            Assert.That(game.Events.Select(e => e.Kind), Is.EqualTo(new[] { MatchEventKind.UnitDestroyed }));

            game.Step();
            Assert.That(game.Events, Is.Empty);
        }

        [Test]
        public void AdvanceRunsWholeTicksAndCapsTheCatchUp()
        {
            var game = NewGame(0);
            var tick = Content.Default.Rules.TickSeconds;

            Assert.That(game.Advance(tick * 0.5f), Is.Zero);
            Assert.That(game.Advance(tick * 0.75f), Is.EqualTo(1));
            Assert.That(game.Advance(tick * 100f), Is.EqualTo(RulesSpec.DefaultMaxCatchUpTicks));
            Assert.That(game.Tick, Is.EqualTo(1 + RulesSpec.DefaultMaxCatchUpTicks));
            Assert.That(game.Advance(tick * 0.5f), Is.LessThanOrEqualTo(1), "the ticks past the cap are dropped, not carried");
        }

        [Test]
        public void AdvanceKeepsTheEventsOfEveryTickItRuns()
        {
            var game = NewGame(0);
            var soldier = UnitsOf(game, FactionSpec.BlueId).First(unit => unit.TypeId == UnitSpec.SoldierId);
            var target = UnitsOf(game, FactionSpec.RedId)[0];
            var tick = Content.Default.Rules.TickSeconds;

            game.Issue(new Command(FactionSpec.BlueId, new[] { soldier.Id }, new Order(HitKind.KindId, OrderTarget.Entity(target.Id), "100")));

            Assert.That(game.Advance(tick * 2.5f), Is.EqualTo(2));
            Assert.That(game.Events.Select(e => (e.Kind, e.EntityId)), Is.EqualTo(new[]
            {
                (MatchEventKind.UnitDestroyed, target.Id),
                (MatchEventKind.OrderDone, soldier.Id),
            }), "the first tick's events survive the second tick");
        }

        [Test]
        public void PlacingABuildingNeedsBuildableGroundThatNoBuildingOrSiteCovers()
        {
            var game = NewGame(0);

            Assert.That(game.CanPlace(BuildingSpec.BarracksId, new Cell(8, 0)), Is.True);
            Assert.That(game.CanPlace(BuildingSpec.BarracksId, new Cell(3, 2)), Is.False, "the headquarters is there");
            Assert.That(game.CanPlace(BuildingSpec.BarracksId, new Cell(8, 3)), Is.False, "rock");
            Assert.That(game.CanPlace(BuildingSpec.BarracksId, new Cell(0, 5)), Is.False, "the ore site at (1, 6)");
            Assert.That(game.CanPlace(BuildingSpec.BarracksId, new Cell(23, 0)), Is.False, "it would reach past the edge");

            var barracks = game.PlaceBuilding(BuildingSpec.BarracksId, FactionSpec.BlueId, new Cell(8, 0));
            Assert.That(game.BuildingAt(new Cell(9, 1)), Is.SameAs(barracks));
            Assert.That(game.IsOpen(new Cell(9, 1)), Is.False);
            Assert.That(game.Events.Select(e => (e.Kind, e.EntityId)), Is.EqualTo(new[] { (MatchEventKind.BuildingPlaced, barracks.Id) }));
            Assert.Throws<ArgumentException>(() => game.PlaceBuilding(BuildingSpec.BarracksId, FactionSpec.RedId, new Cell(9, 1)));
        }

        [Test]
        public void AUnitIsSpawnedOnlyOnOpenGround()
        {
            var game = NewGame(0);

            var unit = game.SpawnUnit(UnitSpec.SoldierId, FactionSpec.RedId, new Vector2(12.5f, 7.5f));
            Assert.That(game.Units[game.Units.Count - 1], Is.SameAs(unit));
            Assert.That(unit.Health, Is.EqualTo(60));
            Assert.Throws<ArgumentException>(() => game.SpawnUnit(UnitSpec.SoldierId, FactionSpec.RedId, new Vector2(0.5f, 7.5f)), "water");
            Assert.Throws<ArgumentException>(() => game.SpawnUnit(UnitSpec.SoldierId, FactionSpec.RedId, new Vector2(3.5f, 2.5f)), "the headquarters");
            Assert.Throws<ArgumentOutOfRangeException>(() => game.SpawnUnit(UnitSpec.SoldierId, "green", new Vector2(12.5f, 1.5f)));
        }

        [Test]
        public void ResourcesAreSpentOnlyWhenTheWholeCostIsInStock()
        {
            var game = NewGame(0);
            var cost = new Dictionary<string, int> { { ResourceSpec.OreId, 150 } };

            Assert.That(game.TrySpend(FactionSpec.BlueId, cost), Is.True);
            Assert.That(game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId), Is.EqualTo(50));
            Assert.That(game.TrySpend(FactionSpec.BlueId, cost), Is.False);
            Assert.That(game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId), Is.EqualTo(50));

            game.AddStock(FactionSpec.BlueId, ResourceSpec.OreId, 100);
            Assert.That(game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId), Is.EqualTo(150));
        }

        [Test]
        public void ASiteRunsOutOnce()
        {
            var game = NewGame(0);
            var site = game.Sites[2];

            Assert.That(game.TakeFromSite(site.Id, 600), Is.EqualTo(600));
            Assert.That(game.TakeFromSite(site.Id, 600), Is.EqualTo(400));
            Assert.That(site.Depleted, Is.True);
            Assert.That(game.TakeFromSite(site.Id, 600), Is.Zero);
            Assert.That(game.Events.Count(e => e.Kind == MatchEventKind.SiteDepleted), Is.EqualTo(1));
        }

        [Test]
        public void SystemsRunAfterTheOrdersInTheirOrder()
        {
            var log = new List<string>();
            var game = new Game(Content.Default, new MatchSetup(
                orders: new OrderKinds().Register(new WaitKind()),
                systems: new IMatchSystem[] { new LogSystem("a", log), new LogSystem("b", log) }));

            game.Step();
            game.Step();

            Assert.That(log, Is.EqualTo(_systemLog));
        }

        [Test]
        public void TheSetupPicksTheMapById()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Game(Content.Default, new MatchSetup(mapId: "nowhere")));
            Assert.That(new Game(Content.Default, new MatchSetup(mapId: MapSpec.DefaultId)).Map, Is.SameAs(MapSpec.Default));
        }

        internal static Game NewGame(int seed)
        {
            var kinds = new OrderKinds().Register(new WanderKind()).Register(new HitKind()).Register(new WaitKind());
            return new Game(Content.Default, new MatchSetup(seed: seed, orders: kinds));
        }

        internal static IReadOnlyList<Unit> UnitsOf(Game game, string factionId)
        {
            return game.Units.Where(unit => unit.FactionId == factionId).ToArray();
        }

        private static Command Wait(Unit unit, int ticks, bool queued = false)
        {
            return new Command(unit.FactionId, new[] { unit.Id }, new Order(WaitKind.KindId, OrderTarget.At(new Vector2(ticks, 0f))), queued);
        }

        // 種と命令の並びを決めて 200 刻み回し、状態を 1 つの文字列にする。
        private static string Play(int seed)
        {
            var game = NewGame(seed);
            var blue = UnitsOf(game, FactionSpec.BlueId);
            var red = UnitsOf(game, FactionSpec.RedId);
            var soldier = blue.First(unit => unit.TypeId == UnitSpec.SoldierId);
            var events = new StringBuilder();
            for (var tick = 0; tick < 200; tick++)
            {
                if (tick == 0)
                {
                    game.Issue(new Command(FactionSpec.BlueId, blue.Select(unit => unit.Id).ToArray(), new Order(WanderKind.KindId, OrderTarget.At(new Vector2(150f, 0f)))));
                    game.Issue(new Command(FactionSpec.RedId, red.Select(unit => unit.Id).ToArray(), new Order(WanderKind.KindId, OrderTarget.At(new Vector2(80f, 0f)))));
                }

                if (tick == 40)
                {
                    game.Issue(new Command(FactionSpec.BlueId, new[] { soldier.Id }, new Order(HitKind.KindId, OrderTarget.Entity(red[0].Id), "2")));
                    game.Issue(new Command(
                        FactionSpec.BlueId, new[] { soldier.Id }, new Order(WanderKind.KindId, OrderTarget.At(new Vector2(30f, 0f))), queued: true));
                }

                game.Step();
                foreach (var e in game.Events)
                {
                    events.Append(e.Tick).Append(':').Append(e.Kind).Append(':').Append(e.EntityId).Append(' ');
                }
            }

            var state = new StringBuilder();
            state.Append("tick ").Append(game.Tick).Append('\n');
            foreach (var unit in game.Units)
            {
                state.Append(unit.Id).Append(' ').Append(unit.TypeId).Append(' ').Append(unit.FactionId)
                    .Append(' ').Append(unit.Position.X.ToString("R", CultureInfo.InvariantCulture))
                    .Append(' ').Append(unit.Position.Y.ToString("R", CultureInfo.InvariantCulture))
                    .Append(' ').Append(unit.Health).Append(' ').Append(unit.Orders.Count).Append('\n');
            }

            foreach (var building in game.Buildings)
            {
                state.Append(building.Id).Append(' ').Append(building.Health).Append('\n');
            }

            return state.Append(events).ToString();
        }

        private sealed class LogSystem : IMatchSystem
        {
            private readonly string _name;
            private readonly List<string> _log;

            public LogSystem(string name, List<string> log)
            {
                _name = name;
                _log = log;
            }

            public void Advance(Game game)
            {
                _log.Add(_name + game.Tick.ToString(CultureInfo.InvariantCulture));
            }
        }
    }
}

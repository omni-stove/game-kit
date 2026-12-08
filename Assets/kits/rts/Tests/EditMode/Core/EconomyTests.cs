using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // 既定のマップ (crossing) の青の拠点 (Id 5、左上 (2, 1) の 3x3) と作業員 (Id 6〜8)、鉱石の置き場 (Id 1〜4) で確かめる。
    public sealed class EconomyTests
    {
        private const int _headquarters = 5;
        private const int _nearOre = 1;
        private const int _northOre = 3;

        private static readonly string[] _workerOnly = { UnitSpec.WorkerId };
        private static readonly string[] _workerAndSoldier = { UnitSpec.WorkerId, UnitSpec.SoldierId };
        private static readonly string[] _soldierOnly = { UnitSpec.SoldierId };
        private static readonly string[] _needsBarracks = { BuildingSpec.BarracksId };
        private static readonly string[] _bothKinds = { RtsEconomy.GatherKindId, RtsEconomy.BuildKindId };

        [Test]
        public void GatheringCarriesOreFromTheSiteToTheHeadquarters()
        {
            var (game, economy) = NewGame();
            var worker = Workers(game)[0];
            var delivered = new List<EconomyEvent>();

            game.Issue(Gather(worker, _nearOre));
            for (var i = 0; i < 600; i++)
            {
                game.Step();
                delivered.AddRange(economy.Events.Where(e => e.Kind == EconomyEventKind.Delivered));
            }

            var gained = Stock(game) - RulesSpec.DefaultStartingOre;
            Assert.That(gained, Is.GreaterThan(0));
            Assert.That(gained % WorkerSpec.DefaultCarry, Is.Zero, "the worker hands over whole loads");
            Assert.That(delivered.Select(e => (e.EntityId, e.SourceId, e.TypeId, e.Amount)).Distinct().ToArray(), Is.EqualTo(new[]
            {
                (worker.Id, _headquarters, ResourceSpec.OreId, WorkerSpec.DefaultCarry),
            }));
            Assert.That(delivered.Sum(e => e.Amount), Is.EqualTo(gained));
            game.TryFindSite(_nearOre, out var site);
            Assert.That(site.Remaining, Is.EqualTo(SiteSpec.DefaultAmount - gained - economy.CarriedAmount(worker.Id)));
            Assert.That(worker.CurrentOrder.KindId, Is.EqualTo(RtsEconomy.GatherKindId), "the worker keeps going back and forth");
        }

        [Test]
        public void AWorkerMovesToANearbySiteWhenItsSiteRunsOut()
        {
            var (game, economy) = NewGame(new RtsEconomySpec(searchRadius: 20f));
            var worker = Workers(game)[0];
            game.TakeFromSite(_nearOre, SiteSpec.DefaultAmount - WorkerSpec.DefaultCarry);

            game.Issue(Gather(worker, _nearOre));
            for (var i = 0; i < 1500; i++)
            {
                game.Step();
            }

            game.TryFindSite(_nearOre, out var near);
            game.TryFindSite(_northOre, out var north);
            Assert.That(near.Depleted, Is.True);
            Assert.That(north.Remaining, Is.LessThan(1000), "(12, 3) is the closest ore to (1, 6) within 20 cells");
            Assert.That(Stock(game), Is.GreaterThan(RulesSpec.DefaultStartingOre + WorkerSpec.DefaultCarry));
            Assert.That(worker.CurrentOrder.KindId, Is.EqualTo(RtsEconomy.GatherKindId));
            Assert.That(economy.CarriedAmount(worker.Id), Is.InRange(0, WorkerSpec.DefaultCarry));
        }

        [Test]
        public void AWorkerWithNoSiteNearbyHandsOverWhatItCarriesAndStops()
        {
            var (game, _) = NewGame();
            var worker = Workers(game)[0];
            game.TakeFromSite(_nearOre, SiteSpec.DefaultAmount - WorkerSpec.DefaultCarry);

            game.Issue(Gather(worker, _nearOre));
            var done = false;
            for (var i = 0; i < 600 && !done; i++)
            {
                game.Step();
                done = game.Events.Any(e => e.Kind == MatchEventKind.OrderDone && e.EntityId == worker.Id);
            }

            Assert.That(done, Is.True, "the default search radius of 10 cells reaches no other ore from (1, 6)");
            Assert.That(worker.Orders, Is.Empty);
            Assert.That(Stock(game), Is.EqualTo(RulesSpec.DefaultStartingOre + WorkerSpec.DefaultCarry));
        }

        [Test]
        public void OnlyWorkersTakeGatherAndBuildOrders()
        {
            var (game, _) = NewGame();
            var soldier = GameTests.UnitsOf(game, FactionSpec.BlueId).First(unit => unit.TypeId == UnitSpec.SoldierId);

            game.Issue(Gather(soldier, _nearOre));
            game.Issue(Build(soldier, BuildingSpec.BarracksId, new Cell(8, 0)));
            game.Step();

            Assert.That(
                game.Events.Where(e => e.Kind == MatchEventKind.OrderRefused).Select(e => e.TypeId).ToArray(),
                Is.EqualTo(_bothKinds));
        }

        [Test]
        public void ProducingWithoutEnoughOreIsRefusedAndSpendsNothing()
        {
            var (game, economy) = NewGame();
            game.TrySpend(FactionSpec.BlueId, Ore(RulesSpec.DefaultStartingOre - 20));

            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.NotEnoughResources));
            Assert.That(Stock(game), Is.EqualTo(20));
            Assert.That(economy.QueueOf(_headquarters), Is.Empty);
        }

        [Test]
        public void AProducedUnitAppearsBesideTheBuildingWhenItsTimeIsUp()
        {
            var (game, economy) = NewGame();
            var before = game.Units.Count;

            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.None));
            Assert.That(Stock(game), Is.EqualTo(RulesSpec.DefaultStartingOre - RtsEconomySpec.DefaultWorkerCost), "the cost is paid when queued");

            // 10 秒 × 20 刻み。
            for (var i = 0; i < 199; i++)
            {
                game.Step();
            }

            Assert.That(game.Units, Has.Count.EqualTo(before));
            Assert.That(economy.ProductionProgress(_headquarters), Is.EqualTo(199f / 200f));

            game.Step();
            var produced = game.Units[game.Units.Count - 1];
            Assert.That(game.Units, Has.Count.EqualTo(before + 1));
            Assert.That(produced.TypeId, Is.EqualTo(UnitSpec.WorkerId));
            Assert.That(produced.FactionId, Is.EqualTo(FactionSpec.BlueId));
            Assert.That(produced.Position, Is.EqualTo(new Vector2(3.5f, 0.5f)), "the free cell beside the headquarters closest to its center, top row first");
            Assert.That(economy.Events.Select(e => (e.Kind, e.EntityId, e.SourceId)).ToArray(), Is.EqualTo(new[]
            {
                (EconomyEventKind.Produced, produced.Id, _headquarters),
            }));
            Assert.That(economy.QueueOf(_headquarters), Is.Empty);
        }

        [Test]
        public void TheEventsOfEveryTickOfAnAdvanceStayUntilTheNextStep()
        {
            var (game, economy) = NewGame();
            economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId);
            for (var i = 0; i < 199; i++)
            {
                game.Step();
            }

            // 0.125 秒は 2 刻み。1 刻み目で作り終え、2 刻み目は何も起きない。
            Assert.That(game.Advance(0.125f), Is.EqualTo(2));
            var produced = game.Units[game.Units.Count - 1];
            Assert.That(economy.Events.Select(e => (e.Kind, e.EntityId, e.Tick)).ToArray(), Is.EqualTo(new[]
            {
                (EconomyEventKind.Produced, produced.Id, 200),
            }));

            game.Step();

            Assert.That(economy.Events, Is.Empty);
        }

        [Test]
        public void AWorkerProducedWithARallyOnASiteStartsGathering()
        {
            var (game, economy) = NewGame();

            Assert.That(economy.SetRally(game, FactionSpec.BlueId, _headquarters, OrderTarget.Entity(_nearOre)), Is.EqualTo(EconomyRefusal.None));
            economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId);
            for (var i = 0; i < 201; i++)
            {
                game.Step();
            }

            var produced = game.Units[game.Units.Count - 1];
            Assert.That(produced.CurrentOrder.KindId, Is.EqualTo(RtsEconomy.GatherKindId));
            Assert.That(produced.CurrentOrder.Target.EntityId, Is.EqualTo(_nearOre));
        }

        [Test]
        public void TheQueueHoldsAsManyAsTheDataSaysAndCancellingRefunds()
        {
            var (game, economy) = NewGame();
            game.AddStock(FactionSpec.BlueId, ResourceSpec.OreId, 1000);

            for (var i = 0; i < BuildingEconomySpec.DefaultQueueLength; i++)
            {
                Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.None));
            }

            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.QueueFull));
            var stock = Stock(game);
            Assert.That(economy.CancelLast(game, FactionSpec.BlueId, _headquarters), Is.EqualTo(EconomyRefusal.None));
            Assert.That(Stock(game), Is.EqualTo(stock + RtsEconomySpec.DefaultWorkerCost));
            Assert.That(economy.QueueOf(_headquarters), Has.Count.EqualTo(BuildingEconomySpec.DefaultQueueLength - 1));
        }

        [Test]
        public void ProducingIsRefusedForOthersBuildingsAndUnitsTheBuildingDoesNotMake()
        {
            var (game, economy) = NewGame();
            var red = game.Buildings.First(building => building.FactionId == FactionSpec.RedId);

            Assert.That(economy.Produce(game, FactionSpec.BlueId, red.Id, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.NotOwned));
            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.CannotProduce));
            Assert.That(economy.Produce(game, FactionSpec.BlueId, 999, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.UnknownBuilding));
            Assert.That(economy.CancelLast(game, FactionSpec.BlueId, _headquarters), Is.EqualTo(EconomyRefusal.QueueEmpty));
            Assert.That(Stock(game), Is.EqualTo(RulesSpec.DefaultStartingOre));
        }

        [Test]
        public void ThePopulationCapRefusesQueueingAndHoldsTheQueue()
        {
            // 拠点が人口の上限を 6 にする。青は作業員 3 と兵 1 で 4 を使っている。
            var (game, economy) = NewGame(new RtsEconomySpec(buildings: new[]
            {
                new BuildingEconomySpec(BuildingSpec.HeadquartersId, Ore(400), 60f, produces: _workerOnly, population: 6, dropOff: true),
            }));
            game.AddStock(FactionSpec.BlueId, ResourceSpec.OreId, 1000);

            Assert.That(economy.PopulationCap(game, FactionSpec.BlueId), Is.EqualTo(6));
            Assert.That(economy.PopulationUsed(game, FactionSpec.BlueId), Is.EqualTo(4));
            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.None));
            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.None));
            var stock = Stock(game);
            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.PopulationCapped));
            Assert.That(Stock(game), Is.EqualTo(stock), "a refused unit costs nothing");

            // 列に入れた後で人口が増えると、上限に当たった先頭はそこで止まる。
            game.SpawnUnit(UnitSpec.SoldierId, FactionSpec.BlueId, new Vector2(12.5f, 1.5f));
            var events = new List<EconomyEvent>();
            for (var i = 0; i < 600; i++)
            {
                game.Step();
                events.AddRange(economy.Events);
            }

            Assert.That(events.Count(e => e.Kind == EconomyEventKind.Produced), Is.EqualTo(1));
            Assert.That(events.Count(e => e.Kind == EconomyEventKind.ProductionBlocked), Is.EqualTo(1), "told once, not every tick");
            Assert.That(economy.QueueOf(_headquarters), Has.Count.EqualTo(1));
            Assert.That(economy.ProductionProgress(_headquarters), Is.Zero);
            Assert.That(economy.PopulationUsed(game, FactionSpec.BlueId), Is.EqualTo(6));
        }

        [Test]
        public void ABuildingIsPaidForWhenPlacedAndCanBeAttackedWhileItGoesUp()
        {
            var (game, economy) = NewGame();
            var worker = Workers(game)[0];
            var origin = new Cell(8, 0);

            game.Issue(Build(worker, BuildingSpec.BarracksId, origin));
            var barracks = StepUntilPlaced(game, origin);

            Assert.That(barracks.TypeId, Is.EqualTo(BuildingSpec.BarracksId));
            Assert.That(economy.IsUnderConstruction(barracks.Id), Is.True);
            Assert.That(barracks.Health, Is.EqualTo(1));
            Assert.That(Stock(game), Is.EqualTo(RulesSpec.DefaultStartingOre - RtsEconomySpec.DefaultBarracksCost));
            Assert.That(economy.CanProduce(game, FactionSpec.BlueId, barracks.Id, UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.UnderConstruction));

            // 30 秒 × 20 刻み = 600 刻みで、体力は 800 × 建てた刻み / 600 まで増える。
            for (var i = 0; i < 100; i++)
            {
                game.Step();
            }

            Assert.That(barracks.Health, Is.EqualTo(800 * 100 / 600));
            Assert.That(economy.ConstructionProgress(barracks.Id), Is.EqualTo(100f / 600f));
            Assert.That(game.Damage(barracks.Id, 30), Is.True);

            var constructed = false;
            for (var i = 0; i < 600 && !constructed; i++)
            {
                game.Step();
                constructed = economy.Events.Any(e => e.Kind == EconomyEventKind.Constructed && e.EntityId == barracks.Id);
            }

            Assert.That(constructed, Is.True);
            Assert.That(economy.IsUnderConstruction(barracks.Id), Is.False);
            Assert.That(barracks.Health, Is.EqualTo(800 - 30), "the damage taken while building stays");
            Assert.That(worker.Orders, Is.Empty);
            game.AddStock(FactionSpec.BlueId, ResourceSpec.OreId, RtsEconomySpec.DefaultSoldierCost);
            Assert.That(economy.CanProduce(game, FactionSpec.BlueId, barracks.Id, UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.None));
        }

        [Test]
        public void DestroyingABuildingWhileItGoesUpStopsTheBuilder()
        {
            var (game, economy) = NewGame();
            var worker = Workers(game)[0];
            var origin = new Cell(8, 0);

            game.Issue(Build(worker, BuildingSpec.BarracksId, origin));
            var barracks = StepUntilPlaced(game, origin);
            game.Damage(barracks.Id, 1);
            game.Step();

            Assert.That(game.Events.Any(e => e.Kind == MatchEventKind.OrderFailed && e.EntityId == worker.Id), Is.True);
            Assert.That(economy.IsUnderConstruction(barracks.Id), Is.False);
            Assert.That(game.TryFindBuilding(barracks.Id, out _), Is.False);
        }

        [Test]
        public void BuildingIsRefusedWithoutTheRequiredBuildingFinished()
        {
            // 2 つ目の拠点には兵舎が要る。兵舎は何も要らない。
            var (game, economy) = NewGame(new RtsEconomySpec(buildings: new[]
            {
                new BuildingEconomySpec(
                    BuildingSpec.HeadquartersId, Ore(400), 60f, produces: _workerOnly, population: 10, dropOff: true, requires: _needsBarracks),
                new BuildingEconomySpec(BuildingSpec.BarracksId, Ore(150), 30f, produces: _soldierOnly),
            }));
            var workers = Workers(game);
            var site = new Cell(8, 0);
            game.AddStock(FactionSpec.BlueId, ResourceSpec.OreId, 1000);

            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.HeadquartersId, site), Is.EqualTo(EconomyRefusal.MissingRequirement));
            game.Issue(Build(workers[0], BuildingSpec.HeadquartersId, site));
            game.Step();
            Assert.That(
                game.Events.Any(e => e.Kind == MatchEventKind.OrderRefused && e.EntityId == workers[0].Id && e.TypeId == RtsEconomy.BuildKindId), Is.True);

            var barracksCell = new Cell(13, 0);
            game.Issue(Build(workers[1], BuildingSpec.BarracksId, barracksCell));
            var barracks = StepUntilPlaced(game, barracksCell);
            Assert.That(
                economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.HeadquartersId, site),
                Is.EqualTo(EconomyRefusal.MissingRequirement),
                "a barracks that is still going up does not count");

            for (var i = 0; i < 700 && economy.IsUnderConstruction(barracks.Id); i++)
            {
                game.Step();
            }

            Assert.That(economy.IsUnderConstruction(barracks.Id), Is.False);
            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.HeadquartersId, site), Is.EqualTo(EconomyRefusal.None));
        }

        [Test]
        public void ProducingIsRefusedWithoutTheRequiredBuilding()
        {
            var (game, economy) = NewGame(new RtsEconomySpec(
                units: new[]
                {
                    new UnitEconomySpec(UnitSpec.WorkerId, Ore(50)),
                    new UnitEconomySpec(UnitSpec.SoldierId, Ore(100), requires: _needsBarracks),
                },
                buildings: new[]
                {
                    new BuildingEconomySpec(BuildingSpec.HeadquartersId, Ore(400), produces: _workerAndSoldier, population: 10, dropOff: true),
                    new BuildingEconomySpec(BuildingSpec.BarracksId, Ore(150)),
                }));

            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.MissingRequirement));
            Assert.That(Stock(game), Is.EqualTo(RulesSpec.DefaultStartingOre));

            game.PlaceBuilding(BuildingSpec.BarracksId, FactionSpec.BlueId, new Cell(13, 0));
            Assert.That(economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.None));
        }

        [Test]
        public void BuildingIsRefusedWhereTheGridDoesNotAllowIt()
        {
            var (game, economy) = NewGame();
            var worker = Workers(game)[0];

            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.BarracksId, new Cell(8, 3)), Is.EqualTo(EconomyRefusal.CannotPlace), "rock");
            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.BarracksId, new Cell(5, 1)), Is.EqualTo(EconomyRefusal.CannotPlace), "workers stand there");
            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.BarracksId, new Cell(23, 0)), Is.EqualTo(EconomyRefusal.CannotPlace), "past the edge");
            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, "tower", new Cell(8, 0)), Is.EqualTo(EconomyRefusal.UnknownBuilding));
            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.HeadquartersId, new Cell(8, 0)), Is.EqualTo(EconomyRefusal.NotEnoughResources));
            Assert.That(economy.CanBuild(game, FactionSpec.BlueId, BuildingSpec.BarracksId, new Cell(8, 0)), Is.EqualTo(EconomyRefusal.None));

            game.Issue(Build(worker, BuildingSpec.BarracksId, new Cell(8, 3)));
            game.Step();
            Assert.That(game.Events.Any(e => e.Kind == MatchEventKind.OrderRefused && e.EntityId == worker.Id), Is.True);
        }

        [Test]
        public void AnEconomyThatNamesUnknownIdsIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => new RtsEconomy(Content.Default, new RtsEconomySpec(workers: new[] { new WorkerSpec("ghost") })));
            Assert.That(e.Message, Does.Contain("workers[0].unitId"));
        }

        [Test]
        public void AnEconomyServesOneGame()
        {
            var (game, economy) = NewGame();
            var other = new Game(Content.Default, new MatchSetup());

            Assert.That(economy.PopulationCap(game, FactionSpec.BlueId), Is.EqualTo(RtsEconomySpec.DefaultHeadquartersPopulation));
            Assert.Throws<ArgumentException>(() => economy.PopulationCap(other, FactionSpec.BlueId));
        }

        [Test]
        public void TheSameCommandsGiveTheSameEconomy()
        {
            var first = Play();
            var second = Play();

            Assert.That(second, Is.EqualTo(first));
        }

        private static (Game Game, RtsEconomy Economy) NewGame(RtsEconomySpec spec = null)
        {
            var economy = new RtsEconomy(Content.Default, spec);
            var game = new Game(Content.Default, new MatchSetup(orders: economy.RegisterOrders(new OrderKinds()), systems: new IMatchSystem[] { economy }));
            return (game, economy);
        }

        private static Unit[] Workers(Game game)
        {
            return GameTests.UnitsOf(game, FactionSpec.BlueId).Where(unit => unit.TypeId == UnitSpec.WorkerId).ToArray();
        }

        private static int Stock(Game game)
        {
            return game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId);
        }

        private static Dictionary<string, int> Ore(int amount)
        {
            return new Dictionary<string, int> { { ResourceSpec.OreId, amount } };
        }

        private static Command Gather(Unit unit, int siteId)
        {
            return new Command(unit.FactionId, new[] { unit.Id }, new Order(RtsEconomy.GatherKindId, OrderTarget.Entity(siteId)));
        }

        private static Command Build(Unit unit, string buildingId, Cell origin)
        {
            return new Command(unit.FactionId, new[] { unit.Id }, new Order(RtsEconomy.BuildKindId, OrderTarget.AtCell(origin), buildingId));
        }

        private static Building StepUntilPlaced(Game game, Cell origin)
        {
            for (var i = 0; i < 200; i++)
            {
                game.Step();
                var building = game.BuildingAt(origin);
                if (building != null)
                {
                    return building;
                }
            }

            Assert.Fail("the building was not placed at " + origin);
            return null;
        }

        // 採集・建設・生産を混ぜて 800 刻み回し、状態を 1 つの文字列にする。
        private static string Play()
        {
            var (game, economy) = NewGame();
            var workers = Workers(game);
            game.Issue(Gather(workers[0], _nearOre));
            game.Issue(Gather(workers[1], _northOre));
            game.Issue(Build(workers[2], BuildingSpec.BarracksId, new Cell(8, 0)));
            economy.Produce(game, FactionSpec.BlueId, _headquarters, UnitSpec.WorkerId);
            for (var i = 0; i < 800; i++)
            {
                game.Step();
            }

            return string.Join(
                "\n",
                game.Units.Select(unit => unit.Id + " " + unit.Position.X.ToString("R", CultureInfo.InvariantCulture)
                    + " " + unit.Position.Y.ToString("R", CultureInfo.InvariantCulture) + " " + economy.CarriedAmount(unit.Id))
                .Concat(game.Buildings.Select(building => building.Id + " " + building.Health))
                .Concat(game.Sites.Select(site => site.Id + " " + site.Remaining))
                .Append(Stock(game).ToString(CultureInfo.InvariantCulture)));
        }
    }
}

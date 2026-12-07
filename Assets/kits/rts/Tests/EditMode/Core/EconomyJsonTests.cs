using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class EconomyJsonTests
    {
        [Test]
        public void TheShippedEconomyMatchesTheDefaults()
        {
            var spec = EconomyJson.Parse(Shipped(), "economy.json", ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults);
            var expected = RtsEconomySpec.Default;

            Assert.That(spec, Is.Not.SameAs(expected));
            Assert.That(spec.MaxPopulation, Is.EqualTo(expected.MaxPopulation));
            Assert.That(spec.SearchRadius, Is.EqualTo(expected.SearchRadius));
            Assert.That(spec.RallyOrderKind, Is.EqualTo(expected.RallyOrderKind));
            Assert.That(
                spec.Workers.Select(w => (w.UnitId, w.Carry, w.GatherSeconds)),
                Is.EqualTo(expected.Workers.Select(w => (w.UnitId, w.Carry, w.GatherSeconds))));
            Assert.That(spec.Units.Select(Describe), Is.EqualTo(expected.Units.Select(Describe)));
            Assert.That(spec.Buildings.Select(Describe), Is.EqualTo(expected.Buildings.Select(Describe)));
        }

        [Test]
        public void TheDefaultsFitTheDefaultContent()
        {
            Assert.That(EconomyCheck.Find(RtsEconomySpec.Default, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaultsAndEmptyListsMeanNone()
        {
            var spec = Parse("{ 'maxPopulation': 50, 'units': [], 'buildings': [] }");

            Assert.That(spec.MaxPopulation, Is.EqualTo(50));
            Assert.That(spec.SearchRadius, Is.EqualTo(RtsEconomySpec.DefaultSearchRadius));
            Assert.That(spec.Workers, Has.Count.EqualTo(RtsEconomySpec.DefaultWorkers.Count));
            Assert.That(spec.Units, Is.Empty);
            Assert.That(spec.Buildings, Is.Empty);
        }

        [Test]
        public void ParseReadsEveryItem()
        {
            var spec = Parse(
                "{ 'workers': [ { 'unitId': 'worker', 'carry': 5, 'gatherSeconds': 1.5 } ], "
                + "'units': [ { 'unitId': 'worker', 'cost': { 'ore': 30 }, 'seconds': 4, 'population': 2, 'requires': [ 'barracks' ] } ], "
                + "'buildings': [ { 'buildingId': 'barracks', 'cost': { 'ore': 90 }, 'seconds': 12, 'queueLength': 2, 'produces': [ 'worker' ], "
                + "'population': 3, 'dropOff': true, 'requires': [ 'headquarters' ] } ] }");

            Assert.That(spec.TryFindWorker(UnitSpec.WorkerId, out var worker), Is.True);
            Assert.That((worker.Carry, worker.GatherSeconds), Is.EqualTo((5, 1.5f)));
            Assert.That(spec.TryFindUnit(UnitSpec.WorkerId, out var unit), Is.True);
            Assert.That(Describe(unit), Is.EqualTo("worker ore=30 4 2 barracks"));
            Assert.That(spec.TryFindBuilding(BuildingSpec.BarracksId, out var building), Is.True);
            Assert.That(Describe(building), Is.EqualTo("barracks ore=90 12 2 worker 3 True headquarters"));
            Assert.That(spec.TryFindBuilding(BuildingSpec.HeadquartersId, out _), Is.False);
        }

        [Test]
        public void UnknownIdsAreRejectedWhereTheyAreWritten()
        {
            Assert.That(Rejected("{ 'workers': [ { 'unitId': 'ghost' } ] }").Item, Is.EqualTo("workers[0].unitId"));
            Assert.That(Rejected("{ 'units': [ { 'unitId': 'worker', 'cost': { 'gold': 1 } } ] }").Item, Is.EqualTo("units[0].cost.gold"));
            Assert.That(Rejected("{ 'units': [ { 'unitId': 'worker', 'requires': [ 'tower' ] } ] }").Item, Is.EqualTo("units[0].requires[0]"));
            Assert.That(Rejected("{ 'buildings': [ { 'buildingId': 'tower' } ] }").Item, Is.EqualTo("buildings[0].buildingId"));
            Assert.That(
                Rejected("{ 'units': [ { 'unitId': 'worker' } ], 'buildings': [ { 'buildingId': 'barracks', 'produces': [ 'soldier' ] } ] }").Item,
                Is.EqualTo("buildings[0].produces[0]"),
                "a unit with no cost or time cannot be produced");
        }

        [Test]
        public void BadValuesAreRejectedWhereTheyAreWritten()
        {
            Assert.That(Rejected("{ 'workers': [ { 'unitId': 'worker', 'carry': 0 } ] }").Item, Is.EqualTo("workers[0].carry"));
            Assert.That(Rejected("{ 'units': [ { 'unitId': 'worker', 'seconds': 0 } ] }").Item, Is.EqualTo("units[0].seconds"));
            Assert.That(Rejected("{ 'units': [ { 'unitId': 'worker', 'cost': { 'ore': -1 } } ] }").Item, Is.EqualTo("units[0].cost.ore"));
            Assert.That(Rejected("{ 'buildings': [ { 'buildingId': 'barracks', 'queueLength': 0 } ] }").Item, Is.EqualTo("buildings[0].queueLength"));
            Assert.That(Rejected("{ 'units': [ { 'unitId': 'worker' }, { 'unitId': 'worker' } ] }").Item, Is.EqualTo("units[1].unitId"));
            Assert.That(Rejected("{ 'maxPopulation': -1 }").Item, Is.EqualTo("maxPopulation"));
            Assert.That(Rejected("{ 'harvest': 1 }").Item, Is.EqualTo("harvest"));
        }

        [Test]
        public void ADuplicateIdIsRefusedAtTheSecondEntryOfItsList()
        {
            Assert.That(
                Rejected("{ 'workers': [ { 'unitId': 'worker' }, { 'unitId': 'worker' } ] }").Message,
                Does.Contain("item 'workers[1].unitId' is invalid: id 'worker' is used by more than one entry of workers"));
            Assert.That(
                Rejected("{ 'buildings': [ { 'buildingId': 'barracks' }, { 'buildingId': 'barracks' } ] }").Message,
                Does.Contain("item 'buildings[1].buildingId' is invalid: id 'barracks' is used by more than one entry of buildings"));
        }

        [Test]
        public void AnUnknownIdNamesTheListItIsMissingFrom()
        {
            var problem = EconomyCheck.Find(
                new RtsEconomySpec(workers: new[] { new WorkerSpec("ghost") }), ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults);

            Assert.That(problem.File, Is.EqualTo(EconomyCheck.File));
            Assert.That(problem.Item, Is.EqualTo("workers[0].unitId"));
            Assert.That(problem.Problem, Is.EqualTo("'ghost' is not in the units (known: worker, soldier, archer, rider)"));
        }

        [Test]
        public void ReadFallsBackToTheDefaultsAndSaysWhy()
        {
            var problems = new List<string>();

            Assert.That(EconomyJson.Read(new ContentSource(null, "Rts/economy"), Content.Default, problems), Is.SameAs(RtsEconomySpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Rts] no 'Rts/economy' was found; using the built-in defaults"));

            problems.Clear();
            Assert.That(EconomyJson.Read(new ContentSource(Json.Of("{ 'carry': 1 }"), "Rts/economy"), Content.Default, problems), Is.SameAs(RtsEconomySpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Rts] ").And.Contain("carry").And.EndWith("; using the built-in defaults"));

            problems.Clear();
            Assert.That(EconomyJson.Read(new ContentSource(Shipped(), "Rts/economy"), Content.Default, problems), Is.Not.SameAs(RtsEconomySpec.Default));
            Assert.That(problems, Is.Empty);
        }

        private static RtsEconomySpec Parse(string json)
        {
            return EconomyJson.Parse(Json.Of(json), "economy.json", ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults);
        }

        private static TuningJsonException Rejected(string json)
        {
            return Assert.Throws<TuningJsonException>(() => Parse(json));
        }

        private static string Describe(UnitEconomySpec unit)
        {
            return unit.UnitId + " " + Cost(unit.Cost) + " " + unit.Seconds + " " + unit.Population + " " + string.Join(",", unit.Requires);
        }

        private static string Describe(BuildingEconomySpec building)
        {
            return building.BuildingId + " " + Cost(building.Cost) + " " + building.Seconds + " " + building.QueueLength
                + " " + string.Join(",", building.Produces) + " " + building.Population + " " + building.DropOff + " " + string.Join(",", building.Requires);
        }

        private static string Cost(IReadOnlyDictionary<string, int> cost)
        {
            return string.Join(",", cost.OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => entry.Key + "=" + entry.Value));
        }

        private static string Shipped()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "Resources", "Rts", "economy.json");
                    if (File.Exists(path))
                    {
                        return File.ReadAllText(path);
                    }
                }
            }

            throw new FileNotFoundException("the shipped economy.json was not found above the test directory");
        }
    }
}

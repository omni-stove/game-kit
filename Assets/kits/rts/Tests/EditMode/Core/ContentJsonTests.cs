using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private static readonly string[] _smallRows = { "....", "...." };

        [Test]
        public void EmptyFilesKeepTheDefaults()
        {
            var problems = new List<string>();

            var content = Read(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default));
            Assert.That(content.Maps[0], Is.SameAs(MapSpec.Default));
            Assert.That(content.Units, Is.SameAs(UnitSpec.Defaults));
            Assert.That(content.Rules.TicksPerSecond, Is.EqualTo(RulesSpec.DefaultTicksPerSecond));
        }

        [Test]
        public void AMapThatUsesTheOtherFilesIsRead()
        {
            var problems = new List<string>();

            var content = Read(problems, maps: Json.Map());

            Assert.That(problems, Is.Empty);
            Assert.That(content.FindMap("small").Width, Is.EqualTo(8));
        }

        [Test]
        public void BrokenJsonIsRefusedWithItsFileNameAndOnlyThatFileFallsBack()
        {
            var problems = new List<string>();

            var content = Read(problems, units: "{ \"units\": [ ", maps: Json.Map());

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Rts] rts units JSON 'Rts/units' is not valid JSON"));
            Assert.That(problems[0], Does.EndWith("; using the built-in defaults"));
            Assert.That(content.Units, Is.SameAs(UnitSpec.Defaults));
            Assert.That(content.HasMap("small"), Is.True, "the map only uses default units, so it still reads");
        }

        [Test]
        public void AMissingFileIsReportedByName()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource(null, "Rts/rules"), Found("factions", "{}"), Found("terrain", "{}"), Found("resources", "{}"), Found("units", "{}"),
                Found("buildings", "{}"), Found("maps", "{}"), DefeatKinds.Standard(), problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Rts] no 'Rts/rules' was found; using the built-in defaults"));
            Assert.That(content.Rules, Is.SameAs(RulesSpec.Default));
        }

        [Test]
        public void ADuplicateIdIsRefusedAtTheSecondEntry()
        {
            var problems = new List<string>();

            Read(problems, units: Json.Of("{ 'units': [ { 'id': 'worker' }, { 'id': 'soldier' }, { 'id': 'worker' } ] }"));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'Rts/units' item 'units[2].id' is invalid: id 'worker' is used by more than one entry of units"));
        }

        [Test]
        public void AnUnknownUnitInAMapIsRefusedWithTheMapFileAndPlace()
        {
            var problems = new List<string>();
            var starts =
                "[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'headquarters', 'cell': [0, 0] } ], 'units': [ { 'unitId': 'knight', 'cell': [3, 0] } ] }, "
                + "{ 'factionId': 'red', 'buildings': [ { 'buildingId': 'headquarters', 'cell': [5, 0] } ] } ]";

            var content = Read(problems, maps: Json.Map(starts));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'Rts/maps' item 'maps[0].starts[0].units[0].unitId' is invalid: 'knight' is not in the units"));
            Assert.That(content.Maps[0], Is.SameAs(MapSpec.Default));
        }

        [Test]
        public void AMapThatNeedsAUnitFromAFileThatFellBackIsRefusedToo()
        {
            var problems = new List<string>();
            var starts =
                "[ { 'factionId': 'blue', 'units': [ { 'unitId': 'knight', 'cell': [3, 0] } ] }, "
                + "{ 'factionId': 'red', 'units': [ { 'unitId': 'knight', 'cell': [4, 2] } ] } ]";

            Read(problems, units: Json.Of("{ 'units': [ { 'id': 'knight', 'radius': 0.9 } ] }"), maps: Json.Map(starts));

            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Does.Contain("'Rts/units' item 'units[0].radius' is invalid"));
            Assert.That(problems[1], Does.Contain("'Rts/maps' item 'maps[0].starts[0].units[0].unitId'"));
        }

        [Test]
        public void AnUnknownResourceInTheRulesIsRefusedWithTheRulesFileAndPlace()
        {
            var problems = new List<string>();

            Read(problems, rules: Json.Of("{ 'startingStock': { 'ore': 10, 'gold': 5 } }"));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'Rts/rules' item 'startingStock.gold' names the resource 'gold', which is not in the resources"));
        }

        [Test]
        public void AnUnknownTypeInADefeatConditionIsRefusedWithTheRulesFileAndPlace()
        {
            var problems = new List<string>();

            Read(problems, rules: Json.Of("{ 'defeat': [ { 'kind': 'typesLost', 'ids': ['soldier', 'tower'] } ] }"));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'Rts/rules' item 'defeat[0].ids[1]' is invalid: 'tower' is in neither the units nor the buildings"));
        }

        [Test]
        public void AnUnregisteredDefeatKindIsRefusedWithTheRulesFileAndPlace()
        {
            var problems = new List<string>();

            Read(problems, rules: Json.Of("{ 'defeat': [ { 'kind': 'timeUp' } ] }"));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'Rts/rules' item 'defeat[0].kind' is invalid: 'timeUp' is not a registered defeat kind"));
        }

        [Test]
        public void ADefeatKindGivenTheWrongIdsIsRefusedAtTheCondition()
        {
            var problems = new List<string>();

            Read(problems, rules: Json.Of("{ 'defeat': [ { 'kind': 'basesLost' }, { 'kind': 'typesLost' } ] }"));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'Rts/rules' item 'defeat[1]' is invalid"));
        }

        [Test]
        public void ContentBuiltInCodeIsCheckedTheSameWay()
        {
            var map = new MapSpec(
                "small",
                rows: _smallRows,
                starts: new[]
                {
                    new StartSpec(FactionSpec.BlueId, null, new[] { new PlacementSpec(UnitSpec.WorkerId, new Cell(0, 0)) }),
                    new StartSpec("green", null, new[] { new PlacementSpec(UnitSpec.WorkerId, new Cell(3, 1)) }),
                },
                sites: Array.Empty<SiteSpec>(),
                landmarks: Array.Empty<LandmarkSpec>());

            var e = Assert.Throws<ArgumentException>(() => new Content(
                RulesSpec.Default, FactionSpec.Defaults, TerrainSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, new[] { map }));
            Assert.That(e.Message, Does.Contain("map 'small' starts[1].factionId: 'green' is not in the factions"));
        }

        internal static Content Read(
            ICollection<string> problems,
            string rules = "{}",
            string factions = "{}",
            string terrain = "{}",
            string resources = "{}",
            string units = "{}",
            string buildings = "{}",
            string maps = "{}",
            DefeatKinds defeatKinds = null)
        {
            return ContentJson.Read(
                Found("rules", rules),
                Found("factions", factions),
                Found("terrain", terrain),
                Found("resources", resources),
                Found("units", units),
                Found("buildings", buildings),
                Found("maps", maps),
                defeatKinds ?? DefeatKinds.Standard(),
                problems);
        }

        private static ContentSource Found(string file, string text)
        {
            return new ContentSource(text, "Rts/" + file);
        }
    }
}

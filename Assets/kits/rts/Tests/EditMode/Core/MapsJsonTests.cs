using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class MapsJsonTests
    {
        private const string _source = "Rts/maps";
        private static readonly string[] _fordAliases = { "浅瀬", "フォード" };

        [Test]
        public void EveryPartOfAMapIsRead()
        {
            var maps = Parse(Json.Map(extra: Json.Of(
                "'sites': [ { 'resourceId': 'ore', 'cell': [3, 2], 'amount': 700 }, { 'resourceId': 'ore', 'cell': [7, 3] } ], "
                + "'landmarks': [ { 'id': 'ford', 'nameKey': 'landmark.ford', 'cell': [4, 3], 'reading': 'あさせ', 'aliases': ['浅瀬', 'フォード'] } ]")));

            var map = maps[0];
            Assert.That(map.Id, Is.EqualTo("small"));
            Assert.That(map.NameKey, Is.EqualTo("map.small"));
            Assert.That(map.Width, Is.EqualTo(8));
            Assert.That(map.Height, Is.EqualTo(4));
            Assert.That(map.TerrainIdAt(new Cell(3, 3)), Is.EqualTo(TerrainSpec.WaterId));
            Assert.That(map.TerrainIdAt(new Cell(2, 3)), Is.EqualTo(TerrainSpec.GroundId));

            Assert.That(map.Sites, Has.Count.EqualTo(2));
            Assert.That(map.Sites[0].ResourceId, Is.EqualTo(ResourceSpec.OreId));
            Assert.That(map.Sites[0].Cell, Is.EqualTo(new Cell(3, 2)));
            Assert.That(map.Sites[0].Amount, Is.EqualTo(700));
            Assert.That(map.Sites[1].Amount, Is.EqualTo(SiteSpec.DefaultAmount));

            Assert.That(map.Starts, Has.Count.EqualTo(2));
            Assert.That(map.Starts[1].FactionId, Is.EqualTo(FactionSpec.RedId));
            Assert.That(map.Starts[1].Buildings[0].TypeId, Is.EqualTo(BuildingSpec.HeadquartersId));
            Assert.That(map.Starts[1].Buildings[0].Cell, Is.EqualTo(new Cell(5, 0)));
            Assert.That(map.Starts[1].Units[0].TypeId, Is.EqualTo(UnitSpec.WorkerId));
            Assert.That(map.Starts[1].Units[0].Cell, Is.EqualTo(new Cell(4, 2)));

            var ford = map.Landmarks[0];
            Assert.That(ford.Id, Is.EqualTo("ford"));
            Assert.That(ford.NameKey, Is.EqualTo("landmark.ford"));
            Assert.That(ford.Cell, Is.EqualTo(new Cell(4, 3)));
            Assert.That(ford.Reading, Is.EqualTo("あさせ"));
            Assert.That(ford.Aliases, Is.EqualTo(_fordAliases));
            Assert.That(ford.Voice.Id, Is.EqualTo("ford"));
            Assert.That(map.TryFindLandmark("ford", out var found), Is.True);
            Assert.That(found, Is.SameAs(ford));
        }

        [Test]
        public void SitesAndLandmarksLeftOutAreNone()
        {
            var map = Parse(Json.Map())[0];

            Assert.That(map.Sites, Is.Empty);
            Assert.That(map.Landmarks, Is.Empty);
        }

        [Test]
        public void MapsLeftOutAreTheDefaultMap()
        {
            Assert.That(Parse("{}"), Is.SameAs(MapsJson.Defaults));
        }

        [Test]
        public void BrokenJsonIsRefusedWithTheFileName()
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse("{ \"maps\": [ { \"id\": "));

            Assert.That(e.Message, Does.StartWith("rts maps JSON 'Rts/maps' is not valid JSON"));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ARowOfAnotherWidthIsRefusedAtThatRow()
        {
            AssertRefused(
                Json.Of("{ 'maps': [ { 'id': 'a', 'rows': [ '....', '...' ], 'legend': { '.': 'ground' }, 'starts': [] } ] }"),
                "maps[0].rows[1]");
        }

        [Test]
        public void ACharacterMissingFromTheLegendIsRefusedAtItsRow()
        {
            AssertRefused(
                Json.Of("{ 'maps': [ { 'id': 'a', 'rows': [ '....', '..x.' ], 'legend': { '.': 'ground' }, 'starts': [] } ] }"),
                "maps[0].rows[1]");
        }

        [Test]
        public void ALegendThatNamesAnUnknownTerrainIsRefusedAtTheKey()
        {
            var map = Json.Map().Replace("\"~\": \"water\"", "\"~\": \"lava\"", StringComparison.Ordinal);

            AssertRefused(map, "maps[0].legend.~", "'lava' is not in the terrain");
        }

        [Test]
        public void ARequiredPartLeftOutIsRefused()
        {
            AssertRefused(Json.Of("{ 'maps': [ { 'id': 'a', 'rows': [ '....' ], 'legend': { '.': 'ground' } } ] }"), "maps[0].starts");
        }

        [Test]
        public void AMapWithOneFactionIsRefused()
        {
            AssertRefused(Json.Map("[ { 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [3, 0] } ] } ]"), "maps[0].starts");
        }

        [Test]
        public void AFactionWithTwoStartsIsRefused()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [3, 0] } ] }, "
                    + "{ 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [4, 0] } ] } ]"),
                "maps[0].starts[1].factionId");
        }

        [Test]
        public void AStartWithNothingIsRefused()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [3, 0] } ] }, { 'factionId': 'red' } ]"),
                "maps[0].starts[1].buildings");
        }

        [Test]
        public void AnUnknownFactionIsRefused()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [3, 0] } ] }, "
                    + "{ 'factionId': 'green', 'units': [ { 'unitId': 'worker', 'cell': [4, 0] } ] } ]"),
                "maps[0].starts[1].factionId",
                "'green' is not in the factions");
        }

        [Test]
        public void AnUnknownBuildingIsRefused()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'tower', 'cell': [0, 0] } ] }, "
                    + "{ 'factionId': 'red', 'units': [ { 'unitId': 'worker', 'cell': [4, 0] } ] } ]"),
                "maps[0].starts[0].buildings[0].buildingId",
                "'tower' is not in the buildings");
        }

        [Test]
        public void ABuildingOnWaterIsRefusedAtItsCell()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'barracks', 'cell': [2, 2] } ] }, "
                    + "{ 'factionId': 'red', 'units': [ { 'unitId': 'worker', 'cell': [7, 0] } ] } ]"),
                "maps[0].starts[0].buildings[0].cell",
                "on terrain 'water', which cannot be built on");
        }

        [Test]
        public void ABuildingPastTheEdgeIsRefusedAtItsCell()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'barracks', 'cell': [7, 0] } ] }, "
                    + "{ 'factionId': 'red', 'units': [ { 'unitId': 'worker', 'cell': [0, 0] } ] } ]"),
                "maps[0].starts[0].buildings[0].cell",
                "outside the map");
        }

        [Test]
        public void OverlappingBuildingsAreRefusedAtTheSecond()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'headquarters', 'cell': [0, 0] } ] }, "
                    + "{ 'factionId': 'red', 'buildings': [ { 'buildingId': 'barracks', 'cell': [2, 1] } ] } ]"),
                "maps[0].starts[1].buildings[0].cell",
                "overlaps the one at starts[0].buildings[0]");
        }

        [Test]
        public void AUnitOnWaterOrInsideABuildingIsRefusedAtItsCell()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [3, 3] } ] }, "
                    + "{ 'factionId': 'red', 'units': [ { 'unitId': 'worker', 'cell': [4, 0] } ] } ]"),
                "maps[0].starts[0].units[0].cell",
                "which cannot be passed");
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'buildings': [ { 'buildingId': 'headquarters', 'cell': [0, 0] } ], 'units': [ { 'unitId': 'worker', 'cell': [1, 1] } ] }, "
                    + "{ 'factionId': 'red', 'units': [ { 'unitId': 'worker', 'cell': [4, 0] } ] } ]"),
                "maps[0].starts[0].units[0].cell",
                "inside the building at starts[0].buildings[0]");
        }

        [Test]
        public void ACellOutsideTheMapIsRefusedAtThatCell()
        {
            AssertRefused(
                Json.Map("[ { 'factionId': 'blue', 'units': [ { 'unitId': 'worker', 'cell': [8, 0] } ] }, "
                    + "{ 'factionId': 'red', 'units': [ { 'unitId': 'worker', 'cell': [4, 0] } ] } ]"),
                "maps[0].starts[0].units[0].cell",
                "outside the 8x4 map");
        }

        [Test]
        public void AnUnknownResourceAtASiteIsRefused()
        {
            AssertRefused(
                Json.Map(extra: Json.Of("'sites': [ { 'resourceId': 'gold', 'cell': [3, 2] } ]")),
                "maps[0].sites[0].resourceId",
                "'gold' is not in the resources");
        }

        [Test]
        public void ASiteUnderABuildingIsRefused()
        {
            AssertRefused(
                Json.Map(extra: Json.Of("'sites': [ { 'resourceId': 'ore', 'cell': [1, 1] } ]")),
                "maps[0].sites[0].cell",
                "inside the building at starts[0].buildings[0]");
        }

        [Test]
        public void ASiteWithNothingToTakeIsRefused()
        {
            AssertRefused(Json.Map(extra: Json.Of("'sites': [ { 'resourceId': 'ore', 'cell': [3, 2], 'amount': 0 } ]")), "maps[0].sites[0].amount");
        }

        [Test]
        public void TwoLandmarksWithTheSameIdAreRefused()
        {
            AssertRefused(
                Json.Map(extra: Json.Of("'landmarks': [ { 'id': 'ford', 'cell': [4, 3], 'reading': 'あさせ' }, { 'id': 'ford', 'cell': [3, 3], 'reading': 'かわ' } ]")),
                "maps[0].landmarks[1].id");
        }

        [Test]
        public void TwoLandmarksCalledTheSameAreRefused()
        {
            AssertRefused(
                Json.Map(extra: Json.Of(
                    "'landmarks': [ { 'id': 'ford', 'cell': [4, 3], 'reading': 'あさせ', 'aliases': ['かわ'] }, { 'id': 'river', 'cell': [3, 3], 'reading': 'かわ' } ]")),
                "maps[0].landmarks[1].aliases",
                "as landmark 'ford' is");
        }

        [Test]
        public void ALandmarkNeedsAReadingThatCanBeSaid()
        {
            AssertRefused(Json.Map(extra: Json.Of("'landmarks': [ { 'id': 'ford', 'cell': [4, 3] } ]")), "maps[0].landmarks[0].reading");
            AssertRefused(Json.Map(extra: Json.Of("'landmarks': [ { 'id': 'ford', 'cell': [4, 3], 'reading': '!?' } ]")), "maps[0].landmarks[0].reading");
        }

        [Test]
        public void TwoMapsWithTheSameIdAreRefused()
        {
            var one = Json.Map();
            var map = one.Substring(one.IndexOf('[') + 1, one.LastIndexOf(']') - one.IndexOf('[') - 1);

            AssertRefused("{ \"maps\": [" + map + ", " + map + "] }", "maps[1].id", "id 'small' is used by more than one map");
        }

        [Test]
        public void AnEmptyListOfMapsIsRefused()
        {
            AssertRefused("{ \"maps\": [] }", "maps", "maps must list at least one map");
        }

        private static IReadOnlyList<MapSpec> Parse(string text)
        {
            return MapsJson.Parse(
                text, _source, TerrainSpec.Defaults, FactionSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults);
        }

        private static void AssertRefused(string text, string item, string problem = null)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(text));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.Contain("'" + _source + "'"));
            Assert.That(e.Message, Does.Contain("item '" + item + "'"));
            if (problem != null)
            {
                Assert.That(e.Message, Does.Contain(problem));
            }
        }
    }
}

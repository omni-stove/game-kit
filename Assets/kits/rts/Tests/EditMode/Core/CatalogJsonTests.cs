using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class CatalogJsonTests
    {
        [Test]
        public void EveryItemOfAUnitIsRead()
        {
            var units = UnitsJson.Parse(
                Json.Of("{ 'units': [ { 'id': 'scout', 'nameKey': 'unit.scout', 'visualId': 'look.scout', 'maxHealth': 30, 'speed': 4.5, 'radius': 0.25 } ] }"),
                "Rts/units");

            var scout = units.Find("scout");
            Assert.That(scout.NameKey, Is.EqualTo("unit.scout"));
            Assert.That(scout.VisualId, Is.EqualTo("look.scout"));
            Assert.That(scout.MaxHealth, Is.EqualTo(30));
            Assert.That(scout.Speed, Is.EqualTo(4.5f));
            Assert.That(scout.Radius, Is.EqualTo(0.25f));
        }

        [Test]
        public void UnitItemsLeftOutKeepTheirDefaults()
        {
            var scout = UnitsJson.Parse(Json.Of("{ 'units': [ { 'id': 'scout' } ] }"), "Rts/units").Find("scout");

            Assert.That(scout.NameKey, Is.Empty);
            Assert.That(scout.VisualId, Is.Empty);
            Assert.That(scout.MaxHealth, Is.EqualTo(UnitSpec.DefaultMaxHealth));
            Assert.That(scout.Speed, Is.EqualTo(UnitSpec.DefaultSpeed));
            Assert.That(scout.Radius, Is.EqualTo(UnitSpec.DefaultRadius));
        }

        [Test]
        public void EveryItemOfABuildingIsRead()
        {
            var buildings = BuildingsJson.Parse(
                Json.Of("{ 'buildings': [ { 'id': 'tower', 'nameKey': 'building.tower', 'visualId': 'look.tower', 'maxHealth': 300, 'width': 1, 'height': 2, 'base': true } ] }"),
                "Rts/buildings");

            var tower = buildings.Find("tower");
            Assert.That(tower.NameKey, Is.EqualTo("building.tower"));
            Assert.That(tower.VisualId, Is.EqualTo("look.tower"));
            Assert.That(tower.MaxHealth, Is.EqualTo(300));
            Assert.That(tower.Width, Is.EqualTo(1));
            Assert.That(tower.Height, Is.EqualTo(2));
            Assert.That(tower.IsBase, Is.True);
            Assert.That(tower.Covers(new Cell(4, 4), new Cell(4, 5)), Is.True);
            Assert.That(tower.Covers(new Cell(4, 4), new Cell(5, 4)), Is.False);
        }

        [Test]
        public void EveryItemOfATerrainFactionAndResourceIsRead()
        {
            var terrain = TerrainJson.Parse(
                Json.Of("{ 'terrain': [ { 'id': 'mud', 'nameKey': 'terrain.mud', 'visualId': 'look.mud', 'passable': true, 'buildable': false } ] }"), "Rts/terrain");
            var factions = FactionsJson.Parse(Json.Of("{ 'factions': [ { 'id': 'green', 'nameKey': 'faction.green', 'visualId': 'look.green' } ] }"), "Rts/factions");
            var resources = ResourcesJson.Parse(Json.Of("{ 'resources': [ { 'id': 'gas', 'nameKey': 'resource.gas', 'visualId': 'look.gas' } ] }"), "Rts/resources");

            var mud = terrain.Find("mud");
            Assert.That((mud.NameKey, mud.VisualId, mud.Passable, mud.Buildable), Is.EqualTo(("terrain.mud", "look.mud", true, false)));
            var green = factions.Find("green");
            Assert.That((green.NameKey, green.VisualId), Is.EqualTo(("faction.green", "look.green")));
            var gas = resources.Find("gas");
            Assert.That((gas.NameKey, gas.VisualId), Is.EqualTo(("resource.gas", "look.gas")));
        }

        [Test]
        public void AListLeftOutIsTheDefaultListAndAnEmptyOneIsRefused()
        {
            Assert.That(UnitsJson.Parse("{}", "Rts/units"), Is.SameAs(UnitSpec.Defaults));

            var e = Assert.Throws<TuningJsonException>(() => UnitsJson.Parse(Json.Of("{ 'units': [] }"), "Rts/units"));
            Assert.That(e.Item, Is.EqualTo("units"));
        }

        [TestCase("{ 'units': [ { 'id': 'scout', 'maxHealth': 0 } ] }", "units[0].maxHealth")]
        [TestCase("{ 'units': [ { 'id': 'scout', 'speed': -1 } ] }", "units[0].speed")]
        [TestCase("{ 'units': [ { 'id': 'scout', 'radius': 0.6 } ] }", "units[0].radius")]
        [TestCase("{ 'units': [ { 'id': ' ' } ] }", "units[0].id")]
        [TestCase("{ 'units': [ { 'nameKey': 'unit.scout' } ] }", "units[0].id")]
        [TestCase("{ 'units': [ { 'id': 'scout', 'armor': 2 } ] }", "units[0].armor")]
        [TestCase("{ 'unit': [] }", "unit")]
        public void ABadUnitIsRefusedAtItsItem(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => UnitsJson.Parse(Json.Of(text), "Rts/units"));

            Assert.That(e.SourceName, Is.EqualTo("Rts/units"));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [TestCase("{ 'buildings': [ { 'id': 'tower', 'width': 0 } ] }", "buildings[0].width")]
        [TestCase("{ 'buildings': [ { 'id': 'tower', 'height': -2 } ] }", "buildings[0].height")]
        [TestCase("{ 'buildings': [ { 'id': 'tower', 'base': 'yes' } ] }", "buildings[0].base")]
        [TestCase("{ 'buildings': [ { 'id': 'tower' }, { 'id': 'tower' } ] }", "buildings[1].id")]
        public void ABadBuildingIsRefusedAtItsItem(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => BuildingsJson.Parse(Json.Of(text), "Rts/buildings"));

            Assert.That(e.SourceName, Is.EqualTo("Rts/buildings"));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void ACatalogLooksUpById()
        {
            var units = UnitSpec.Defaults;

            Assert.That(units.Contains(UnitSpec.WorkerId), Is.True);
            Assert.That(units.Contains("knight"), Is.False);
            Assert.That(units.Contains(null), Is.False);
            Assert.That(units.TryFind("knight", out _), Is.False);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => units.Find("knight"));
        }
    }
}

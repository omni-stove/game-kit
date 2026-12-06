using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class CombatJsonTests
    {
        private const string _source = "Rts/combat";

        [Test]
        public void TheCombatValuesAreReadFromTheData()
        {
            var combat = Parse(
                "{ 'armor': [ { 'id': 'light' }, { 'id': 'plate', 'nameKey': 'armor.plate' } ], "
                + "'units': [ { 'id': 'soldier', 'armorId': 'plate', 'sight': 7.5, "
                + "'weapon': { 'range': 3, 'cooldown': 0.5, 'damage': 12, 'targetingId': 'weakest', 'multipliers': { 'plate': 0.5 } } } ], "
                + "'buildings': [ { 'id': 'headquarters', 'armorId': 'plate', 'sight': 2 } ], "
                + "'guardLeash': 1.5, 'sightBlockers': [ 'rock', 'water' ] }");

            Assert.That(combat.Armor.Find("plate").NameKey, Is.EqualTo("armor.plate"));
            var soldier = combat.ForUnit(UnitSpec.SoldierId);
            Assert.That(soldier.ArmorId, Is.EqualTo("plate"));
            Assert.That(soldier.Sight, Is.EqualTo(7.5f));
            Assert.That(soldier.Weapon.Range, Is.EqualTo(3f));
            Assert.That(soldier.Weapon.Cooldown, Is.EqualTo(0.5f));
            Assert.That(soldier.Weapon.CooldownTicks(20), Is.EqualTo(10));
            Assert.That(soldier.Weapon.TargetingId, Is.EqualTo(TargetPickers.WeakestId));
            Assert.That(soldier.Weapon.DamageAgainst("plate"), Is.EqualTo(6));
            Assert.That(soldier.Weapon.DamageAgainst("light"), Is.EqualTo(12));
            Assert.That(combat.ForBuilding(BuildingSpec.HeadquartersId).Sight, Is.EqualTo(2f));
            Assert.That(combat.GuardLeash, Is.EqualTo(1.5f));
            Assert.That(combat.BlocksSight(TerrainSpec.WaterId), Is.True);
        }

        [Test]
        public void ATypeLeftOutWearsTheFirstArmorAndDoesNotShoot()
        {
            var combat = Parse("{ 'units': [ { 'id': 'soldier', 'armorId': 'heavy' } ] }");

            var worker = combat.ForUnit(UnitSpec.WorkerId);
            Assert.That(worker.ArmorId, Is.EqualTo(ArmorSpec.LightId));
            Assert.That(worker.Sight, Is.EqualTo(CombatantSpec.DefaultSight));
            Assert.That(worker.Weapon, Is.Null);
            Assert.That(combat.ForUnit(UnitSpec.SoldierId).Weapon, Is.Null, "a type written without a weapon does not shoot");
        }

        [Test]
        public void AnEmptyFileIsTheDefault()
        {
            var combat = Parse("{}");

            Assert.That(combat.Armor, Is.SameAs(ArmorSpec.Defaults));
            Assert.That(combat.Units, Is.SameAs(CombatSpec.DefaultUnits));
            Assert.That(combat.Buildings, Is.SameAs(CombatSpec.DefaultBuildings));
            Assert.That(combat.GuardLeash, Is.EqualTo(CombatSpec.DefaultGuardLeash));
            Assert.That(combat.SightBlockers, Is.EqualTo(CombatSpec.DefaultSightBlockers));
        }

        [TestCase("{ 'units': [ { 'id': 'knight', 'armorId': 'light' } ] }", "units[0].id")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'cloth' } ] }", "units[0].armorId")]
        [TestCase("{ 'units': [ { 'id': 'worker' } ] }", "units[0].armorId")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'sight': -1 } ] }", "units[0].sight")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'weapon': { 'targetingId': 'random' } } ] }", "units[0].weapon.targetingId")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'weapon': { 'cooldown': 0 } } ] }", "units[0].weapon.cooldown")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'weapon': { 'damage': -3 } } ] }", "units[0].weapon.damage")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'weapon': { 'multipliers': { 'cloth': 2 } } } ] }", "units[0].weapon.multipliers.cloth")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'weapon': { 'multipliers': { 'heavy': -1 } } } ] }", "units[0].weapon.multipliers.heavy")]
        [TestCase("{ 'units': [ { 'id': 'worker', 'armorId': 'light', 'weapon': { 'reload': 1 } } ] }", "units[0].weapon.reload")]
        [TestCase("{ 'buildings': [ { 'id': 'tower', 'armorId': 'structure' } ] }", "buildings[0].id")]
        [TestCase("{ 'armor': [ { 'id': 'light' } ] }", "units")]
        [TestCase("{ 'guardLeash': -1 }", "guardLeash")]
        [TestCase("{ 'sightBlockers': [ 'lava' ] }", "sightBlockers[0]")]
        [TestCase("{ 'weapons': [] }", "weapons")]
        public void ABadValueIsRefusedAtItsItem(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(text));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        private static CombatSpec Parse(string text)
        {
            return CombatJson.Parse(Json.Of(text), _source, UnitSpec.Defaults, BuildingSpec.Defaults, TerrainSpec.Defaults, TargetPickers.Standard());
        }
    }
}

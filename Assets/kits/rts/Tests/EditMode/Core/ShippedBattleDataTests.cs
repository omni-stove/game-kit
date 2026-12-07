using System;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // Resources/Rts の combat と movement が読めて、コードの既定値と同じ中身かを確かめる。JSON を消したときに動きが変わらないようにするため。
    public sealed class ShippedBattleDataTests
    {
        [Test]
        public void TheShippedCombatMatchesTheDefault()
        {
            var combat = CombatJson.Parse(
                Text("combat"), "combat.json", UnitSpec.Defaults, BuildingSpec.Defaults, TerrainSpec.Defaults, TargetPickers.Standard());
            var expected = CombatSpec.Default;

            Assert.That(combat, Is.Not.SameAs(expected));
            Assert.That(combat.Armor.Items.Select(a => (a.Id, a.NameKey)), Is.EqualTo(expected.Armor.Items.Select(a => (a.Id, a.NameKey))));
            Assert.That(combat.Units.Items.Select(Describe), Is.EqualTo(expected.Units.Items.Select(Describe)));
            Assert.That(combat.Buildings.Items.Select(Describe), Is.EqualTo(expected.Buildings.Items.Select(Describe)));
            Assert.That(combat.GuardLeash, Is.EqualTo(expected.GuardLeash));
            Assert.That(combat.SightBlockers, Is.EqualTo(expected.SightBlockers));
        }

        [Test]
        public void TheShippedMovementMatchesTheDefault()
        {
            var movement = MovementJson.Parse(Text("movement"), "movement.json");
            var expected = MovementSpec.Default;

            Assert.That(movement, Is.Not.SameAs(expected));
            Assert.That(
                (movement.ArriveDistance, movement.SettleDistance, movement.StuckSeconds, movement.GiveUpSeconds, movement.SeparationRadius, movement.SeparationStrength),
                Is.EqualTo((expected.ArriveDistance, expected.SettleDistance, expected.StuckSeconds, expected.GiveUpSeconds, expected.SeparationRadius, expected.SeparationStrength)));
            Assert.That(
                (movement.MaxNeighbors, movement.MaxFlowFields, movement.MaxUnits, movement.DefaultFormation),
                Is.EqualTo((expected.MaxNeighbors, expected.MaxFlowFields, expected.MaxUnits, expected.DefaultFormation)));
            Assert.That(
                movement.Formations.Items.Select(f => (f.Id, f.NameKey, f.Shape, f.Spacing, f.Width)),
                Is.EqualTo(expected.Formations.Items.Select(f => (f.Id, f.NameKey, f.Shape, f.Spacing, f.Width))));
        }

        private static string Describe(CombatantSpec combatant)
        {
            var weapon = combatant.Weapon;
            var text = combatant.Id + " " + combatant.ArmorId + " " + combatant.Sight.ToString("R", CultureInfo.InvariantCulture);
            if (weapon == null)
            {
                return text;
            }

            return text + " " + string.Join(
                " ",
                weapon.Range.ToString("R", CultureInfo.InvariantCulture),
                weapon.Cooldown.ToString("R", CultureInfo.InvariantCulture),
                weapon.Damage.ToString(CultureInfo.InvariantCulture),
                weapon.TargetingId,
                string.Join(",", weapon.Multipliers.OrderBy(m => m.Key, StringComparer.Ordinal)
                    .Select(m => m.Key + "=" + m.Value.ToString("R", CultureInfo.InvariantCulture))));
        }

        private static string Text(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "Resources", "Rts", file + ".json");
                    if (File.Exists(path))
                    {
                        return File.ReadAllText(path);
                    }
                }
            }

            throw new FileNotFoundException("the shipped " + file + ".json was not found above the test directory", file);
        }
    }
}

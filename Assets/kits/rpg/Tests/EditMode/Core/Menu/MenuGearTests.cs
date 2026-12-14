using System.Collections.Generic;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class MenuGearTests
    {
        [Test]
        public void ThePreviewGivesTheStatsBeforeAndAfterPuttingOnTheArmor()
        {
            var menu = TestMenu.Start();

            var result = menu.PreviewEquip("hero", "body", TestContent.Armor, out var changes);

            Assert.That(result, Is.EqualTo(EquipResult.Done));
            var byStat = ByStat(changes);
            Assert.That(byStat["maxHp"].Before, Is.EqualTo(20f));
            Assert.That(byStat["maxHp"].After, Is.EqualTo(30f));
            Assert.That(byStat["maxHp"].Difference, Is.EqualTo(10f));
            Assert.That(byStat["attack"].Difference, Is.EqualTo(0f));
            Assert.That(byStat["maxMp"].Difference, Is.EqualTo(0f));
        }

        [Test]
        public void ThePreviewOfTakingOffTheSwordDropsItsAttack()
        {
            var menu = TestMenu.Start();

            menu.PreviewEquip("hero", "weapon", null, out var changes);

            var attack = ByStat(changes)["attack"];
            Assert.That(attack.Before, Is.EqualTo(8f));
            Assert.That(attack.After, Is.EqualTo(5f));
            Assert.That(attack.Difference, Is.EqualTo(-3f));
        }

        [Test]
        public void ThePreviewLeavesTheMemberAsItWas()
        {
            var menu = TestMenu.Start();
            var hero = menu.Game.Party.Find("hero");

            menu.PreviewEquip("hero", "body", TestContent.Armor, out _);

            Assert.That(hero.MaxHp, Is.EqualTo(20));
            Assert.That(hero.Gear.ItemIn("body"), Is.Null);
        }

        [Test]
        public void ThePreviewKeepsModifiersFromOutsideTheSlotAndSendsNoChange()
        {
            var menu = TestMenu.Start();
            var hero = menu.Game.Party.Find("hero");
            hero.Stats.Apply(new GameKit.Core.StatModifier("attack", "blessing", GameKit.Core.StatModifierKind.Flat, 2f, 3f));
            var changed = 0;
            hero.Stats.Changed += () => changed++;

            menu.PreviewEquip("hero", "weapon", null, out var changes);

            // 剣の +3 だけを外し、祝福の +2 は残す: 5 + 3 + 2 = 10 から 5 + 2 = 7
            var attack = ByStat(changes)["attack"];
            Assert.That(attack.Before, Is.EqualTo(10f));
            Assert.That(attack.After, Is.EqualTo(7f));
            Assert.That(changed, Is.EqualTo(0));
            Assert.That(hero.Stats.Modifiers[hero.Stats.Modifiers.Count - 1].RemainingSeconds, Is.EqualTo(3f));
        }

        [Test]
        public void EquippingGivesTheStatsThePreviewPromised()
        {
            var menu = TestMenu.StartOpen();
            var hero = menu.Game.Party.Find("hero");
            menu.Game.Inventory.Add(TestContent.Armor, 1);
            menu.PreviewEquip("hero", "body", TestContent.Armor, out var changes);

            var result = menu.Equip("hero", "body", TestContent.Armor);

            Assert.That(result, Is.EqualTo(EquipResult.Done));
            Assert.That(hero.Gear.ItemIn("body"), Is.EqualTo(TestContent.Armor));
            Assert.That(hero.Stats.Value("maxHp"), Is.EqualTo(ByStat(changes)["maxHp"].After));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Armor), Is.EqualTo(0));
        }

        [Test]
        public void SwappingPutsTheOldGearBackInTheInventory()
        {
            var menu = TestMenu.StartOpen();
            menu.Game.Party.TryAdd("mage");
            menu.Game.Inventory.Add(TestContent.Armor, 1);
            menu.Game.Inventory.Add(TestMenu.Robe, 1);
            menu.Equip("mage", "body", TestContent.Armor);

            var result = menu.Equip("mage", "body", TestMenu.Robe);

            Assert.That(result, Is.EqualTo(EquipResult.Done));
            Assert.That(menu.Game.Party.Find("mage").Gear.ItemIn("body"), Is.EqualTo(TestMenu.Robe));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Armor), Is.EqualTo(1));
            Assert.That(menu.Game.Inventory.CountOf(TestMenu.Robe), Is.EqualTo(0));
        }

        [Test]
        public void GearOnlySomeMembersCanWearIsRefusedForTheOthers()
        {
            var menu = TestMenu.StartOpen();
            menu.Game.Party.TryAdd("mage");
            menu.Game.Inventory.Add(TestMenu.Robe, 1);

            Assert.That(menu.CanWear("hero", TestMenu.Robe), Is.False);
            Assert.That(menu.CanWear("mage", TestMenu.Robe), Is.True);
            Assert.That(menu.PreviewEquip("hero", "body", TestMenu.Robe, out _), Is.EqualTo(EquipResult.CannotWear));
            Assert.That(menu.Equip("hero", "body", TestMenu.Robe), Is.EqualTo(EquipResult.CannotWear));
            Assert.That(menu.Equip("mage", "body", TestMenu.Robe), Is.EqualTo(EquipResult.Done));
        }

        [Test]
        public void GearOfTheWrongKindForTheSlotIsRefused()
        {
            var menu = TestMenu.StartOpen();
            menu.Game.Inventory.Add(TestContent.Armor, 1);

            Assert.That(menu.Equip("hero", "weapon", TestContent.Armor), Is.EqualTo(EquipResult.WrongKind));
        }

        [Test]
        public void GearNotInTheInventoryCannotBePutOn()
        {
            var menu = TestMenu.StartOpen();

            Assert.That(menu.Equip("hero", "body", TestContent.Armor), Is.EqualTo(EquipResult.NotOwned));
            Assert.That(menu.Game.Party.Find("hero").Gear.ItemIn("body"), Is.Null);
        }

        [Test]
        public void GearCannotBeChangedWhileTheMenuIsClosed()
        {
            var menu = TestMenu.Start();
            menu.Game.Inventory.Add(TestContent.Armor, 1);

            Assert.That(menu.Equip("hero", "body", TestContent.Armor), Is.EqualTo(EquipResult.NotOpen));
            Assert.That(menu.Unequip("hero", "weapon"), Is.EqualTo(EquipResult.NotOpen));
        }

        [Test]
        public void TakingGearOffPutsItInTheInventory()
        {
            var menu = TestMenu.StartOpen();
            var hero = menu.Game.Party.Find("hero");

            var result = menu.Unequip("hero", "weapon");

            Assert.That(result, Is.EqualTo(EquipResult.Done));
            Assert.That(hero.Gear.ItemIn("weapon"), Is.Null);
            Assert.That(hero.Stats.Value("attack"), Is.EqualTo(5f));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Sword), Is.EqualTo(1));
            Assert.That(menu.Unequip("hero", "weapon"), Is.EqualTo(EquipResult.SlotEmpty));
        }

        [Test]
        public void MembersOutsideThePartyAreRefused()
        {
            var menu = TestMenu.StartOpen();

            Assert.That(menu.PreviewEquip("mage", "body", TestContent.Armor, out _), Is.EqualTo(EquipResult.UnknownMember));
            Assert.That(menu.PreviewEquip("hero", "head", TestContent.Armor, out _), Is.EqualTo(EquipResult.UnknownSlot));
        }

        private static Dictionary<string, StatChange> ByStat(IReadOnlyList<StatChange> changes)
        {
            var map = new Dictionary<string, StatChange>();
            foreach (var change in changes)
            {
                map.Add(change.StatId, change);
            }

            return map;
        }
    }
}

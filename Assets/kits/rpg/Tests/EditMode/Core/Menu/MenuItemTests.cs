using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class MenuItemTests
    {
        private static readonly StatusEffectSpec _poison = new StatusEffectSpec(TestMenu.Poison, 10f, 1f, 1);

        [Test]
        public void APotionHealsTheChosenMemberUpToTheirMaxHp()
        {
            var menu = TestMenu.StartOpen();
            var hero = menu.Game.Party.Find("hero");
            hero.SetHp(15);

            var result = menu.UseItem(TestContent.Potion, "hero");

            Assert.That(result, Is.EqualTo(ItemUseResult.Done));
            Assert.That(hero.Hp, Is.EqualTo(20));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(1));
        }

        [Test]
        public void AnItemThatWouldDoNothingIsNotUsedUp()
        {
            var menu = TestMenu.StartOpen();

            Assert.That(menu.UseItem(TestContent.Potion, "hero"), Is.EqualTo(ItemUseResult.NoEffect));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(2));
        }

        [Test]
        public void AnAntidoteCuresThePoison()
        {
            var menu = TestMenu.StartOpen();
            menu.Game.Inventory.Add(TestMenu.Antidote, 1);
            menu.Ailments.Of("hero").Afflict(_poison, null, null);

            var result = menu.UseItem(TestMenu.Antidote, "hero");

            Assert.That(result, Is.EqualTo(ItemUseResult.Done));
            Assert.That(menu.Ailments.Has("hero", TestMenu.Poison), Is.False);
            Assert.That(menu.Game.Inventory.CountOf(TestMenu.Antidote), Is.EqualTo(0));
        }

        [Test]
        public void AnItemForEveryoneHealsTheWholeParty()
        {
            var menu = TestMenu.StartOpen();
            menu.Game.Party.TryAdd("mage");
            menu.Game.Inventory.Add(TestMenu.Tonic, 1);
            var hero = menu.Game.Party.Find("hero");
            var mage = menu.Game.Party.Find("mage");
            hero.SetHp(10);
            hero.SetMp(0);
            mage.SetHp(4);

            var result = menu.UseItem(TestMenu.Tonic, null);

            Assert.That(result, Is.EqualTo(ItemUseResult.Done));
            Assert.That(hero.Hp, Is.EqualTo(15));
            Assert.That(hero.Mp, Is.EqualTo(5));
            Assert.That(mage.Hp, Is.EqualTo(9));
        }

        [Test]
        public void AHealingItemDoesNotRaiseAMemberWhoIsDown()
        {
            var menu = TestMenu.StartOpen();
            var hero = menu.Game.Party.Find("hero");
            hero.SetHp(0);

            Assert.That(menu.UseItem(TestContent.Potion, "hero"), Is.EqualTo(ItemUseResult.NoEffect));
            Assert.That(hero.Hp, Is.EqualTo(0));
        }

        [Test]
        public void AnItemForOneMemberNeedsATarget()
        {
            var menu = TestMenu.StartOpen();

            Assert.That(menu.CanUseItem(TestContent.Potion, null), Is.EqualTo(ItemUseResult.NeedsTarget));
            Assert.That(menu.CanUseItem(TestContent.Potion, "mage"), Is.EqualTo(ItemUseResult.UnknownMember));
        }

        [Test]
        public void ItemsWithoutAFieldEffectOrNotHeldAreRefused()
        {
            var menu = TestMenu.StartOpen();
            menu.Game.Inventory.Add(TestMenu.Charm, 1);

            Assert.That(menu.CanUseItem(TestMenu.Charm, "hero"), Is.EqualTo(ItemUseResult.NotUsable));
            Assert.That(menu.CanUseItem(TestMenu.Antidote, "hero"), Is.EqualTo(ItemUseResult.NotOwned));
        }

        [Test]
        public void ItemsCannotBeUsedWhileTheMenuIsClosed()
        {
            var menu = TestMenu.Start();
            menu.Game.Party.Find("hero").SetHp(1);

            Assert.That(menu.UseItem(TestContent.Potion, "hero"), Is.EqualTo(ItemUseResult.NotOpen));
        }
    }
}

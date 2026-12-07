using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rpg.Tests
{
    public sealed class MenuScreenTests
    {
        private const string MaxHpName = ScreenKeys.DefaultStatPrefix + "maxHp" + ScreenKeys.DefaultStatSuffix;
        private const string AttackName = ScreenKeys.DefaultStatPrefix + "attack" + ScreenKeys.DefaultStatSuffix;

        private Game _game;
        private MenuMode _mode;
        private MenuScreen _screen;
        private int _closed;

        [SetUp]
        public void SetUp()
        {
            _game = new Game(ScreenTestContent.Read());
            _mode = new MenuMode(_game, ScreenTestContent.ReadMenu(_game.Content));
            _game.Modes.Register(_mode);
            _screen = new GameObject("Menu").AddComponent<MenuScreen>();
            _screen.Begin(_game, _mode);
            _closed = 0;
            _screen.Closed += () => _closed++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_screen.gameObject);
        }

        private PartyMember Hero => _game.Party.Find(ScreenTestContent.Hero);

        private StandInMenuView View => (StandInMenuView)_screen.View;

        [Test]
        public void OpeningTheMenuShowsTheTopPage()
        {
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] menu opened")));

            _mode.Open();

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Top));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { MenuScreen.StatusRow, MenuScreen.GearRow, MenuScreen.ItemsRow, MenuScreen.CloseRow }));
            Assert.That(View.IsVisible, Is.True);
            Assert.That(View.Current.Facts.Single().Label, Is.EqualTo(ScreenKeys.DefaultMoney));
            Assert.That(View.Current.Facts.Single().Value, Is.EqualTo("50"));
        }

        [Test]
        public void TheStandInDrawsItsListWithTheCoreListDrawer()
        {
            var list = View.List;

            Assert.That(list, Is.Not.Null);
            Assert.That(list.LabelsLeft, Is.True, "names go left and counts or prices right");
            Assert.That(list.TitleHeightPixels, Is.EqualTo(StandInMenuView.TitleHeightPixels));
            Assert.That(list.RowHeightPixels, Is.EqualTo(StandInMenuView.RowHeightPixels));
            Assert.That(list.GapPixels, Is.EqualTo(StandInMenuView.GapPixels));
            Assert.That(list.MarkSizePixels, Is.EqualTo(StandInMenuView.MarkSizePixels));
            Assert.That(list.DisabledAlpha, Is.EqualTo(StandInMenuView.DisabledAlpha));
            Assert.That(list.CenterTitle, Is.False);
        }

        [Test]
        public void TheStatusPageShowsEachMember()
        {
            _game.Party.TryAdd(ScreenTestContent.Mage);
            _mode.Open();

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Status));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Hero, ScreenTestContent.Mage }));
            Assert.That(View.Current.Title, Is.EqualTo("member.hero"));
            Assert.That(View.Current.Facts.Select(f => f.Label), Is.EqualTo(new[]
            {
                ScreenKeys.DefaultLevel, ScreenKeys.DefaultHp, ScreenKeys.DefaultMp, ScreenKeys.DefaultNextLevel, ScreenKeys.DefaultMoney,
            }));
            Assert.That(View.Current.Facts[1].Value, Is.EqualTo("30/30"));
            Assert.That(View.Current.Stats.Single(s => s.Name == AttackName).Before, Is.EqualTo(20f), "17 and 3 from the sword");
            Assert.That(View.Current.Stats.Any(s => s.Changes), Is.False);

            _screen.Tick(ScreenCommand.Right, 0f);

            Assert.That(_screen.MemberIndex, Is.EqualTo(1));
            Assert.That(_screen.Selected, Is.EqualTo(1));
            Assert.That(View.Current.Title, Is.EqualTo("member.mage"));
        }

        [Test]
        public void PickingGearShowsTheDifferenceAndEquipsIt()
        {
            _game.Inventory.Add(ScreenTestContent.Armor, 1);
            _mode.Open();
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Gear));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { "weapon", "body" }));
            Assert.That(_screen.Rows.Select(r => r.Value), Is.EqualTo(new[] { "gear.sword", ScreenKeys.DefaultEmpty }));

            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.GearPick));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { MenuScreen.UnequipRow, ScreenTestContent.Armor }));
            Assert.That(_screen.Rows[0].Enabled, Is.False, "nothing is worn on the body");

            _screen.Tick(ScreenCommand.Down, 0f);

            var maxHp = View.Current.Stats.Single(s => s.Name == MaxHpName);
            Assert.That(maxHp.Before, Is.EqualTo(30f));
            Assert.That(maxHp.After, Is.EqualTo(40f));
            Assert.That(maxHp.Changes, Is.True);
            Assert.That(View.Current.Stats.Single(s => s.Name == AttackName).Changes, Is.False);
            Assert.That(Hero.MaxHp, Is.EqualTo(30), "only previewed");

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] 'hero' slot 'body' <- '" + ScreenTestContent.Armor + "': Done")));
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Gear));
            Assert.That(_screen.SelectedId, Is.EqualTo("body"));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultResultPrefix + "equip.done"));
            Assert.That(Hero.MaxHp, Is.EqualTo(40));
            Assert.That(Hero.Gear.ItemIn("body"), Is.EqualTo(ScreenTestContent.Armor));
            Assert.That(_game.Inventory.CountOf(ScreenTestContent.Armor), Is.EqualTo(0));
        }

        [Test]
        public void TakingOffGearShowsWhatIsLost()
        {
            _mode.Open();
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.SlotId, Is.EqualTo("weapon"));
            Assert.That(_screen.Rows[0].Enabled, Is.True);
            var attack = View.Current.Stats.Single(s => s.Name == AttackName);
            Assert.That(attack.Before, Is.EqualTo(20f));
            Assert.That(attack.After, Is.EqualTo(17f));

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(Hero.Gear.ItemIn("weapon"), Is.Null);
            Assert.That(_game.Inventory.CountOf(ScreenTestContent.Sword), Is.EqualTo(1));
        }

        [Test]
        public void GearTheMemberCannotWearIsGreyedOut()
        {
            _game.Inventory.Add(ScreenTestContent.Robe, 1);
            _mode.Open();
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);

            Assert.That(_screen.SelectedId, Is.EqualTo(ScreenTestContent.Robe));
            Assert.That(_screen.Rows[1].Enabled, Is.False, "only the mage wears the robe");

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.GearPick));
            Assert.That(Hero.Gear.ItemIn("body"), Is.Null);
        }

        [Test]
        public void UsingAnItemHealsTheChosenMember()
        {
            Hero.SetHp(5);
            _mode.Open();
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Items));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Potion }));
            Assert.That(_screen.Rows.Single().Value, Is.EqualTo("2"));

            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.ItemTarget));
            Assert.That(_screen.Rows.Single().Value, Is.EqualTo("5/30"));
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(Hero.Hp, Is.EqualTo(15));
            Assert.That(_game.Inventory.CountOf(ScreenTestContent.Potion), Is.EqualTo(1));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultResultPrefix + "item.done"));
            Assert.That(_screen.Rows.Single().Value, Is.EqualTo("15/30"));
        }

        [Test]
        public void TheShopShowsPricesAndTheGearDifferenceAndSells()
        {
            _mode.OpenShop("village-shop");
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Shop));
            Assert.That(View.Current.Title, Is.EqualTo("shop.village"));

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Buy));
            Assert.That(_screen.Rows.Select(r => r.Value), Is.EqualTo(new[] { "10", "30", "40" }));
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            var maxHp = View.Current.Stats.Single(s => s.Name == MaxHpName);
            Assert.That(maxHp.After - maxHp.Before, Is.EqualTo(10f), "the armor the hero could wear");

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_game.Money, Is.EqualTo(10));
            Assert.That(_game.Inventory.CountOf(ScreenTestContent.Armor), Is.EqualTo(1));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultResultPrefix + "trade.done"));
            Assert.That(_screen.Rows[2].Enabled, Is.False, "40 is more than the 10 left");

            _screen.Tick(ScreenCommand.Cancel, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Sell));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Potion, ScreenTestContent.Armor }));
            Assert.That(_screen.Rows.Select(r => r.Value), Is.EqualTo(new[] { "5", "20" }));
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_game.Money, Is.EqualTo(30));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Potion }));
            Assert.That(_screen.Selected, Is.EqualTo(0));
        }

        [Test]
        public void TheInnRestoresTheParty()
        {
            Hero.SetHp(1);
            _mode.OpenInn("village-inn");
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Inn));
            Assert.That(_screen.Rows.Single().Value, Is.EqualTo("30"));

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(Hero.Hp, Is.EqualTo(Hero.MaxHp));
            Assert.That(_game.Money, Is.EqualTo(20));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultResultPrefix + "inn.done"));
            Assert.That(_screen.Rows.Single().Enabled, Is.False, "20 is less than the 30 a night");
        }

        [Test]
        public void CancellingFromTheTopClosesTheMenu()
        {
            _mode.OpenShop("village-shop");
            _screen.Tick(ScreenCommand.Cancel, 0f);
            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Top));
            Assert.That(_screen.RowIds, Does.Contain(MenuScreen.ShopRow));
            Assert.That(_screen.SelectedId, Is.EqualTo(MenuScreen.ShopRow));

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] menu closed")));
            _screen.Tick(ScreenCommand.Cancel, 0f);

            Assert.That(_screen.Page, Is.EqualTo(MenuPage.Closed));
            Assert.That(_game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(_closed, Is.EqualTo(1));
            Assert.That(View.IsVisible, Is.False);
        }

        [Test]
        public void AScreenForAnotherGameIsRefused()
        {
            var other = new Game(ScreenTestContent.Read());

            Assert.Throws<System.ArgumentException>(() => _screen.Begin(other, _mode));
        }
    }
}

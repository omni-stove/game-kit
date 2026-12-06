using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class MenuModeTests
    {
        [Test]
        public void OpeningAShopSwitchesToTheMenuWithTheShopAlreadySet()
        {
            var menu = TestMenu.Start();
            string seen = null;
            menu.Game.Modes.Changed += (from, to) => seen = menu.Shop?.Id;

            var result = menu.OpenShop("village-shop");

            Assert.That(result, Is.EqualTo(MenuOpenResult.Opened));
            Assert.That(menu.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(seen, Is.EqualTo("village-shop"));
            Assert.That(menu.Inn, Is.Null);
        }

        [Test]
        public void ClosingTheMenuForgetsTheShop()
        {
            var menu = TestMenu.Start();
            menu.OpenShop("village-shop");

            Assert.That(menu.Close(), Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(menu.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(menu.Shop, Is.Null);
        }

        [Test]
        public void OpeningTheInnFromAnOpenMenuSwitchesThePlace()
        {
            var menu = TestMenu.StartOpen();
            var changes = 0;
            menu.FacilityChanged += () => changes++;

            Assert.That(menu.OpenInn("village-inn"), Is.EqualTo(MenuOpenResult.Opened));
            Assert.That(menu.Inn.Id, Is.EqualTo("village-inn"));
            Assert.That(menu.Shop, Is.Null);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void UnknownShopsAndInnsLeaveTheGameInTheField()
        {
            var menu = TestMenu.Start();

            Assert.That(menu.OpenShop("castle-shop"), Is.EqualTo(MenuOpenResult.UnknownShop));
            Assert.That(menu.OpenInn("castle-inn"), Is.EqualTo(MenuOpenResult.UnknownInn));
            Assert.That(menu.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        [Test]
        public void TheMenuCannotOpenDuringABattle()
        {
            var menu = TestMenu.Start();
            menu.Game.StartBattle("slimes");

            Assert.That(menu.OpenShop("village-shop"), Is.EqualTo(MenuOpenResult.NotAllowed));
            Assert.That(menu.Shop, Is.Null);
        }

        [Test]
        public void AMenuNotPluggedIntoTheGameDoesNotOpen()
        {
            var game = new Game(TestMenu.ReadContent());
            var menu = new MenuMode(game, MenuSpec.Empty);

            Assert.That(menu.Open(), Is.EqualTo(MenuOpenResult.NotRegistered));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        [Test]
        public void OpeningTheMenuThroughTheGameAlsoOpensIt()
        {
            var menu = TestMenu.Start();

            menu.Game.OpenMenu();

            Assert.That(menu.IsOpen, Is.True);
            Assert.That(menu.Shop, Is.Null);
        }
    }
}

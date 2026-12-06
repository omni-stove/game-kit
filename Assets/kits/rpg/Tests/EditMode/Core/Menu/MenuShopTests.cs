using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class MenuShopTests
    {
        private static readonly string[] _potionOnly = { "potion" };

        [TestCase(0.7f, 10, 7)]
        [TestCase(0.9f, 10, 9)]
        [TestCase(0.5f, 5, 2)]
        public void TheSellPriceFollowsTheRateWrittenInTheData(float rate, int price, int expected)
        {
            var shop = new ShopSpec("rate-shop", _potionOnly, null, rate);

            Assert.That(shop.SellPriceOf(price), Is.EqualTo(expected));
        }

        [Test]
        public void BuyingPaysThePriceAndPutsTheItemsInTheInventory()
        {
            var menu = TestMenu.Start();
            menu.OpenShop("village-shop");

            var result = menu.Buy(TestContent.Potion, 3);

            Assert.That(result, Is.EqualTo(TradeResult.Done));
            Assert.That(menu.Game.Money, Is.EqualTo(20));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(5));
        }

        [Test]
        public void ItemsCannotBeBoughtWithoutEnoughMoney()
        {
            var menu = TestMenu.Start();
            menu.OpenShop("village-shop");

            var result = menu.Buy(TestContent.Armor, 2);

            Assert.That(result, Is.EqualTo(TradeResult.NotEnoughMoney));
            Assert.That(menu.Game.Money, Is.EqualTo(50));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Armor), Is.EqualTo(0));
        }

        [Test]
        public void TheMoneyLeftAfterABuyLimitsTheNextBuy()
        {
            var menu = TestMenu.Start();
            menu.OpenShop("village-shop");

            Assert.That(menu.Buy(TestContent.Armor), Is.EqualTo(TradeResult.Done));
            Assert.That(menu.Buy(TestContent.Sword), Is.EqualTo(TradeResult.NotEnoughMoney));
            Assert.That(menu.Game.Money, Is.EqualTo(10));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Sword), Is.EqualTo(0));
        }

        [Test]
        public void ItemsTheShopDoesNotStockCannotBeBought()
        {
            var menu = TestMenu.Start();
            menu.OpenShop("village-shop");

            Assert.That(menu.Buy(TestMenu.Antidote), Is.EqualTo(TradeResult.NotInStock));
            Assert.That(menu.Game.Money, Is.EqualTo(50));
        }

        [Test]
        public void SellingPaysTheShopsShareOfThePrice()
        {
            var menu = TestMenu.Start();
            menu.OpenShop("village-shop");

            Assert.That(menu.SellPriceOf(TestContent.Potion), Is.EqualTo(5));
            Assert.That(menu.Sell(TestContent.Potion, 2), Is.EqualTo(TradeResult.Done));
            Assert.That(menu.Game.Money, Is.EqualTo(60));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(0));
        }

        [Test]
        public void ItemsWithoutAPriceOrNotHeldCannotBeSold()
        {
            var menu = TestMenu.Start();
            menu.Game.Inventory.Add(TestMenu.Charm, 1);
            menu.OpenShop("village-shop");

            Assert.That(menu.Sell(TestMenu.Charm), Is.EqualTo(TradeResult.NotSellable));
            Assert.That(menu.Sell(TestContent.Potion, 3), Is.EqualTo(TradeResult.NotOwned));
            Assert.That(menu.Sell(TestContent.Sword), Is.EqualTo(TradeResult.NotOwned));
        }

        [Test]
        public void SellingPastTheMoneyLimitIsRefused()
        {
            var menu = TestMenu.Start();
            menu.Game.AddMoney(1000);
            menu.OpenShop("village-shop");

            Assert.That(menu.Sell(TestContent.Potion), Is.EqualTo(TradeResult.WalletFull));
            Assert.That(menu.Game.Inventory.CountOf(TestContent.Potion), Is.EqualTo(2));
        }

        [Test]
        public void TradingNeedsAnOpenShop()
        {
            var menu = TestMenu.StartOpen();

            Assert.That(menu.Buy(TestContent.Potion), Is.EqualTo(TradeResult.NotOpen));
            Assert.That(menu.Sell(TestContent.Potion), Is.EqualTo(TradeResult.NotOpen));
            Assert.That(menu.Game.Money, Is.EqualTo(50));
        }
    }
}

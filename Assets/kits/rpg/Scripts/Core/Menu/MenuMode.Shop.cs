using System;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed partial class MenuMode
    {
        public const string ItemBuyKind = "item";

        private const int _buyerId = 0;

        // 値段の無い品 (知らない Id) は -1 を返す。
        public int PriceOf(string itemId)
        {
            var item = Content.FindItem(itemId);
            if (item != null)
            {
                return item.Price;
            }

            var gear = Content.FindGear(itemId);
            return gear == null ? -1 : gear.Price;
        }

        // 開いている店の売値。店が開いていないか、値段の無い品なら 0 を返す。
        public int SellPriceOf(string itemId)
        {
            var price = PriceOf(itemId);
            return Shop == null || price <= 0 ? 0 : Shop.SellPriceOf(price);
        }

        // 払えるかと持てるかの判定は core の Economy に任せる。財布の額は保存に入る Game.Money が正なので、買うたびに Game.Money から財布を作る。
        public TradeResult Buy(string itemId, int count = 1)
        {
            SpecGuard.AtLeast(count, 1, nameof(count));
            if (!IsOpen || Shop == null)
            {
                return TradeResult.NotOpen;
            }

            var price = PriceOf(itemId);
            if (!Shop.Sells(itemId) || price < 0)
            {
                return TradeResult.NotInStock;
            }

            // BuyItem の値段は int なので、それを超える額はどの財布でも払えないものとして先に断る。
            var total = (long)price * count;
            if (total > int.MaxValue)
            {
                return TradeResult.NotEnoughMoney;
            }

            var gear = Content.FindGear(itemId);
            var nameKey = gear != null ? gear.NameKey : Content.FindItem(itemId).NameKey;
            var offer = new BuyItem(itemId, gear != null ? gear.Kind : ItemBuyKind, (int)total, nameKey: nameKey);
            var economy = new Economy(new EconomyRules(
                new EconomySpec(startMoney: Game.Money, maxMoney: Math.Max(1, Game.Money)), new BuyCatalog(new[] { offer })));
            economy.AddPlayer(_buyerId, Side.Alpha);
            economy.OpenBuyTime();

            switch (economy.Buy(_buyerId, itemId, _ => Game.Inventory.RoomFor(itemId) >= count))
            {
                case PurchaseVerdict.Bought:
                    break;
                case PurchaseVerdict.NotEnoughMoney:
                    return TradeResult.NotEnoughMoney;
                case PurchaseVerdict.CannotCarry:
                    return TradeResult.NoRoom;
                default:
                    return TradeResult.NotInStock;
            }

            Game.TrySpendMoney(offer.Price);
            Game.Inventory.Add(itemId, count);
            return TradeResult.Done;
        }

        // 値段の無い品 (大事な物) は売らせない。付けている装備は所持品に無いので、外してからでないと売れない。
        public TradeResult Sell(string itemId, int count = 1)
        {
            SpecGuard.AtLeast(count, 1, nameof(count));
            if (!IsOpen || Shop == null)
            {
                return TradeResult.NotOpen;
            }

            if (PriceOf(itemId) <= 0)
            {
                return TradeResult.NotSellable;
            }

            if (Game.Inventory.CountOf(itemId) < count)
            {
                return TradeResult.NotOwned;
            }

            // 上限で溢れた分を黙って捨てると売った品だけ失うので、入りきらない売り方は断る。
            var total = (long)SellPriceOf(itemId) * count;
            if (Game.Money + total > Content.Rules.MaxMoney)
            {
                return TradeResult.WalletFull;
            }

            Game.Inventory.Remove(itemId, count);
            Game.AddMoney((int)total);
            return TradeResult.Done;
        }
    }
}

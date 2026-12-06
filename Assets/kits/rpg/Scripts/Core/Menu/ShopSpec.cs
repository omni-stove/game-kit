using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 買値は道具と装備の price をそのまま使い、店ごとに変えるのは品揃えと売値の割合だけにする。
    public sealed class ShopSpec
    {
        public const float DefaultSellRate = 0.5f;

        public ShopSpec(string id, IReadOnlyList<string> stock, string nameKey = null, float sellRate = DefaultSellRate)
        {
            Id = SpecLists.Id(id, nameof(id));
            Stock = ContentGuard.Ids(stock, false, nameof(stock));
            NameKey = SpecGuard.NameKey(nameKey);
            SellRate = SpecGuard.Fraction(sellRate, nameof(sellRate));
        }

        public string Id { get; }

        public IReadOnlyList<string> Stock { get; }

        public string NameKey { get; }

        public float SellRate { get; }

        public bool Sells(string itemId)
        {
            foreach (var id in Stock)
            {
                if (string.Equals(id, itemId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // 端数を切り捨て、売って買い戻すだけでお金が増えないようにする。float の 0.7f は 0.7 より小さく、.NET の (decimal) 変換はその誤差を残すので、float の精度の内の小数 6 桁に丸めてから掛ける。
        public int SellPriceOf(int price)
        {
            SpecGuard.NonNegative(price, nameof(price));
            return (int)Math.Floor(price * Math.Round((decimal)(double)SellRate, 6));
        }
    }
}

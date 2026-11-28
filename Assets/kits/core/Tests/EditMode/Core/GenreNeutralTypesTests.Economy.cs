using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] EconomyTypes =
        {
            typeof(BuyItem),
            typeof(BuyCatalog),
            typeof(Economy),
            typeof(EconomyRules),
            typeof(EconomySpec),
            typeof(PurchaseVerdict),
            typeof(WalletStatus),
        };
    }
}

using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] ItemsTypes =
        {
            typeof(LootSpec),
            typeof(LootJson),
            typeof(LootLog),
            typeof(LootRoll),
            typeof(StashSpec),
            typeof(StashJson),
            typeof(StashLog),
            typeof(StashSave),
            typeof(ItemCount),
            typeof(ItemSpec),
            typeof(ItemCatalog),
            typeof(Inventory),
            typeof(InventoryRule),
            typeof(InventoryEntry),
            typeof(InventoryMoveResult),
        };
    }
}

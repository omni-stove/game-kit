using System;

namespace GameKit.Core
{
    public sealed class InventoryStoryItems : IStoryItems
    {
        public InventoryStoryItems(Inventory inventory)
        {
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public Inventory Inventory { get; }

        public int CountOf(string itemId)
        {
            return Inventory.CountOf(itemId);
        }

        public int RoomFor(string itemId)
        {
            return Inventory.RoomFor(itemId);
        }

        public int Add(string itemId, int count)
        {
            return Inventory.Add(itemId, count);
        }

        public int Remove(string itemId, int count)
        {
            return Inventory.Remove(itemId, count);
        }
    }
}

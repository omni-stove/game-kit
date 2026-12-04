using System;

namespace GameKit.Core
{
    public sealed class EquippedItem : IEquatable<EquippedItem>
    {
        public EquippedItem(string slotId, string itemId)
        {
            SlotId = SpecLists.Id(slotId, nameof(slotId));
            ItemId = SpecGuard.LowercaseUuid(itemId, nameof(itemId));
        }

        public string SlotId { get; }

        public string ItemId { get; }

        public bool Equals(EquippedItem other)
        {
            return other != null
                && string.Equals(SlotId, other.SlotId, StringComparison.Ordinal)
                && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => Equals(obj as EquippedItem);

        public override int GetHashCode()
        {
            unchecked
            {
                return (StringComparer.Ordinal.GetHashCode(SlotId) * 397) ^ StringComparer.Ordinal.GetHashCode(ItemId);
            }
        }

        public override string ToString() => SlotId + "=" + ItemId;
    }
}

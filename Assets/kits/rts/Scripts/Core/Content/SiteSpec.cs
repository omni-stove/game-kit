using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 資源の置き場。amount は置き場が尽きるまでに採れる量。
    public sealed class SiteSpec
    {
        public const int DefaultAmount = 1500;

        public SiteSpec(string resourceId, Cell cell, int amount = DefaultAmount)
        {
            ResourceId = SpecLists.Id(resourceId, nameof(resourceId));
            Cell = cell;
            Amount = SpecGuard.AtLeast(amount, 1, nameof(amount));
        }

        public string ResourceId { get; }

        public Cell Cell { get; }

        public int Amount { get; }
    }
}

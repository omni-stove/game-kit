using GameKit.Core;

namespace Rpg.Core
{
    public sealed class InnSpec
    {
        public const int DefaultPrice = 10;

        public InnSpec(string id, string nameKey = null, int price = DefaultPrice)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            Price = SpecGuard.NonNegative(price, nameof(price));
        }

        public string Id { get; }

        public string NameKey { get; }

        public int Price { get; }
    }
}

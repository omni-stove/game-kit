using GameKit.Core;

namespace Rpg.Core
{
    // 所持品は core の Inventory で持つので、Id は core の ItemSpec と同じく小文字の UUID にする。battle が null の道具は戦闘で使えない。
    public sealed class RpgItemSpec
    {
        public const int DefaultPrice = 0;
        public const int DefaultMaxStack = 99;

        public RpgItemSpec(
            string id,
            string nameKey = null,
            string descriptionKey = null,
            string iconId = null,
            int price = DefaultPrice,
            int maxStack = DefaultMaxStack,
            BattleEffectSpec battle = null)
        {
            Id = SpecGuard.LowercaseUuid(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            IconId = SpecGuard.ReferenceId(iconId);
            Price = SpecGuard.NonNegative(price, nameof(price));
            MaxStack = ItemSpec.CheckMaxStack(maxStack, nameof(maxStack));
            Battle = battle;
        }

        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string IconId { get; }

        public int Price { get; }

        public int MaxStack { get; }

        public BattleEffectSpec Battle { get; }

        public ItemSpec ToItemSpec()
        {
            return new ItemSpec(Id, NameKey, IconId, MaxStack);
        }
    }
}

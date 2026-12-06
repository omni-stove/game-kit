using System;

namespace GameKit.Core
{
    public sealed class DamagePart
    {
        public const float DefaultMultiplier = 1f;

        // 0 は壊れない部位を表す。
        public const int DefaultDurability = 0;

        // brokenMultiplier を書かなければ、壊れた後も multiplier のまま効く。
        public DamagePart(string id, float multiplier = DefaultMultiplier, int durability = DefaultDurability, float? brokenMultiplier = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Multiplier = SpecGuard.NonNegativeFinite(multiplier, nameof(multiplier));
            if (durability < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(durability), durability, nameof(durability) + " must not be negative");
            }

            Durability = durability;
            BrokenMultiplier = SpecGuard.NonNegativeFinite(brokenMultiplier ?? multiplier, nameof(brokenMultiplier));
        }

        public string Id { get; }

        public float Multiplier { get; }

        public int Durability { get; }

        public float BrokenMultiplier { get; }

        public bool Breakable => Durability > 0;
    }
}

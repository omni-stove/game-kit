using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class CooldownSpec
    {
        public const int DefaultMaxCharges = 1;

        public const float DefaultChargeSeconds = 1f;

        public const float DefaultCooldownSeconds = 0f;

        // どの行動に待ち時間を付けるかはゲームが決めるので、キットは空の一覧を既定にする。
        public static IReadOnlyList<CooldownSpec> DefaultCooldowns { get; } = Array.AsReadOnly(Array.Empty<CooldownSpec>());

        public CooldownSpec(
            string id,
            int maxCharges = DefaultMaxCharges,
            float chargeSeconds = DefaultChargeSeconds,
            float cooldownSeconds = DefaultCooldownSeconds)
        {
            Id = SpecLists.Id(id, nameof(id));
            MaxCharges = SpecGuard.AtLeast(maxCharges, 1, nameof(maxCharges));

            // 0 秒で溜まると回数が意味を持たず、待ち時間だけの行動は maxCharges 1 と cooldownSeconds で書けるので、正の値に限る。
            ChargeSeconds = SpecGuard.PositiveFinite(chargeSeconds, nameof(chargeSeconds));
            CooldownSeconds = SpecGuard.NonNegativeFinite(cooldownSeconds, nameof(cooldownSeconds));
        }

        public string Id { get; }

        public int MaxCharges { get; }

        public float ChargeSeconds { get; }

        public float CooldownSeconds { get; }

        public static IReadOnlyList<CooldownSpec> UniqueById(IReadOnlyList<CooldownSpec> cooldowns)
        {
            if (cooldowns == null)
            {
                throw new ArgumentNullException(nameof(cooldowns));
            }

            return SpecLists.UniqueById(cooldowns, c => c.Id, nameof(cooldowns));
        }

        public static CooldownSpec Find(IReadOnlyList<CooldownSpec> cooldowns, string id)
        {
            if (cooldowns == null)
            {
                throw new ArgumentNullException(nameof(cooldowns));
            }

            return SpecLists.FindById(cooldowns, c => c.Id, id);
        }
    }
}

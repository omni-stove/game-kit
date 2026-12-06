using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rts.Core
{
    // ユニットや建物が撃つ武器。射程は互いの体の縁の間のマスの数で測る。
    public sealed class WeaponSpec
    {
        public const float DefaultRange = 0.5f;
        public const float DefaultCooldown = 1f;
        public const int DefaultDamage = 5;
        public const string DefaultTargetingId = TargetPickers.NearestId;

        private static readonly IReadOnlyDictionary<string, float> _noMultipliers =
            new ReadOnlyDictionary<string, float>(new Dictionary<string, float>(StringComparer.Ordinal));

        public WeaponSpec(
            float range = DefaultRange,
            float cooldown = DefaultCooldown,
            int damage = DefaultDamage,
            string targetingId = DefaultTargetingId,
            IReadOnlyDictionary<string, float> multipliers = null)
        {
            Range = SpecGuard.NonNegativeFinite(range, nameof(range));
            Cooldown = SpecGuard.PositiveFinite(cooldown, nameof(cooldown));
            Damage = SpecGuard.NonNegative(damage, nameof(damage));
            TargetingId = SpecLists.Id(targetingId, nameof(targetingId));

            if (multipliers == null)
            {
                Multipliers = _noMultipliers;
                return;
            }

            var copy = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var entry in multipliers)
            {
                var armorId = SpecLists.Id(entry.Key, nameof(multipliers));
                if (!copy.TryAdd(armorId, SpecGuard.NonNegativeFinite(entry.Value, nameof(multipliers))))
                {
                    throw new ArgumentException(nameof(multipliers) + " names the armor '" + armorId + "' twice", nameof(multipliers));
                }
            }

            Multipliers = new ReadOnlyDictionary<string, float>(copy);
        }

        public float Range { get; }

        // 撃ってから次に撃てるまでの秒数。
        public float Cooldown { get; }

        // 倍率を掛ける前の 1 発のダメージ。
        public int Damage { get; }

        // 狙う相手の選び方。TargetPickers に登録した Id。
        public string TargetingId { get; }

        // 装甲の種類の Id から倍率。書かない装甲には 1 を掛ける。
        public IReadOnlyDictionary<string, float> Multipliers { get; }

        public float MultiplierAgainst(string armorId)
        {
            return armorId != null && Multipliers.TryGetValue(armorId, out var multiplier) ? multiplier : 1f;
        }

        public int DamageAgainst(string armorId)
        {
            return (int)Math.Min(int.MaxValue, Math.Round(Damage * (double)MultiplierAgainst(armorId), MidpointRounding.AwayFromZero));
        }

        // 刻みの数に直す。0 にすると同じ刻みに撃ち続けるので、少なくとも 1 刻み空ける。
        public int CooldownTicks(int ticksPerSecond)
        {
            return Math.Max(1, (int)Math.Ceiling((Cooldown * (double)ticksPerSecond) - 1e-6));
        }
    }
}

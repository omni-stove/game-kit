using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Shooter.Core
{
    // 1 回のキルがどのシューターの統計 (ShooterStats) を数えるかの決まり。
    public sealed class KillStatSpec
    {
        // 武器の Id で近接を見分けるのは、キルの知らせ (KillFeedEntry) が武器の Id だけを持ち、武器の種類を持たないため。
        public static IReadOnlyList<string> DefaultMeleeWeaponIds { get; } = Array.AsReadOnly(new[] { "knife" });

        public static KillStatSpec Default { get; } = new KillStatSpec();

        public KillStatSpec(IReadOnlyList<string> meleeWeaponIds = null)
        {
            MeleeWeaponIds = meleeWeaponIds == null ? DefaultMeleeWeaponIds : CopyIds(meleeWeaponIds, nameof(meleeWeaponIds));
        }

        public IReadOnlyList<string> MeleeWeaponIds { get; }

        public bool IsMelee(string weaponId)
        {
            if (weaponId == null)
            {
                return false;
            }

            foreach (var id in MeleeWeaponIds)
            {
                if (string.Equals(id, weaponId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // 頭と近接は 1 回のキルで両方に当たりうるので、当たる統計をすべて返す。キルそのものは ProgressionLedger が数える。
        public IReadOnlyList<string> StatsOf(KillFeedEntry entry)
        {
            var melee = IsMelee(entry.WeaponId);
            if (!entry.Headshot && !melee)
            {
                return Array.Empty<string>();
            }

            var stats = new List<string>(2);
            if (entry.Headshot)
            {
                stats.Add(ShooterStats.Headshots);
            }

            if (melee)
            {
                stats.Add(ShooterStats.MeleeKills);
            }

            return stats.AsReadOnly();
        }

        private static ReadOnlyCollection<string> CopyIds(IReadOnlyList<string> ids, string name)
        {
            var copy = new string[ids.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(ids[i]))
                {
                    throw new ArgumentException(name + "[" + i.ToString(CultureInfo.InvariantCulture) + "] must not be blank", name);
                }

                copy[i] = ids[i].Trim();
            }

            return Array.AsReadOnly(copy);
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class LootRoll
    {
        public static IReadOnlyList<ItemCount> Roll(LootTable table, Random random)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var picked = new List<ItemCount>();
            for (var i = 0; i < table.Rolls; i++)
            {
                var entry = Pick(table, random.NextDouble());
                Merge(picked, entry.ItemId, CountOf(entry, random.NextDouble()));
            }

            return picked;
        }

        // 乱数を引く所と分けるのは、どの値でどの行が出るかをテストで決め打ちに確かめるため。
        public static LootEntry Pick(LootTable table, double fraction)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (!(fraction >= 0.0) || fraction >= 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "fraction must be in [0, 1)");
            }

            return table.Entries[WeightedPick.Index(table.Entries, entry => entry.Weight, fraction * table.TotalWeight)];
        }

        public static int CountOf(LootEntry entry, double fraction)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (!(fraction >= 0.0) || fraction >= 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "fraction must be in [0, 1)");
            }

            // MaxCount が int.MaxValue のとき MaxCount + 1 が溢れるので long で幅を取る。
            var span = (long)entry.MaxCount - entry.MinCount + 1;
            var offset = (long)(fraction * span);
            return (int)Math.Min(entry.MinCount + offset, entry.MaxCount);
        }

        private static void Merge(List<ItemCount> picked, string itemId, int count)
        {
            for (var i = 0; i < picked.Count; i++)
            {
                if (string.Equals(picked[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    var total = (int)Math.Min((long)picked[i].Count + count, int.MaxValue);
                    picked[i] = new ItemCount(itemId, total);
                    return;
                }
            }

            picked.Add(new ItemCount(itemId, count));
        }
    }
}

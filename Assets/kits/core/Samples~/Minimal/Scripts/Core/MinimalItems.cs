using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // 的のかけら (tuning.json の trophyItemId) の他に持てる物。かけらを 2 か所に書かないよう、ここには載せない。
    public sealed class MinimalItems
    {
        public static readonly MinimalItems Empty = new MinimalItems();

        public MinimalItems(IReadOnlyList<ItemSpec> items = null, IReadOnlyList<ItemCount> starting = null)
        {
            var list = new List<ItemSpec>();
            foreach (var item in items ?? Array.Empty<ItemSpec>())
            {
                if (item == null)
                {
                    throw new ArgumentException("items must not contain null", nameof(items));
                }

                foreach (var other in list)
                {
                    if (string.Equals(other.Id, item.Id, StringComparison.Ordinal))
                    {
                        throw new ArgumentException("items lists " + item.Id + " twice", nameof(items));
                    }
                }

                list.Add(item);
            }

            Items = new ReadOnlyCollection<ItemSpec>(list);

            var start = new List<ItemCount>();
            foreach (var entry in starting ?? Array.Empty<ItemCount>())
            {
                if (entry.ItemId == null)
                {
                    throw new ArgumentException("starting must not contain an empty entry", nameof(starting));
                }

                start.Add(entry);
            }

            Starting = new ReadOnlyCollection<ItemCount>(start);
        }

        public IReadOnlyList<ItemSpec> Items { get; }

        // 遊び直すたびに所持品をこの中身から始める。
        public IReadOnlyList<ItemCount> Starting { get; }
    }
}

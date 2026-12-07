using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public static class StableOrder
    {
        // List.Sort は同じ値の並びを保たないので、書いた順を同じ値の中の順として比べる。
        public static List<T> By<T>(IEnumerable<T> entries, Func<T, double> keyOf)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            if (keyOf == null)
            {
                throw new ArgumentNullException(nameof(keyOf));
            }

            var written = new List<T>();
            var keys = new List<double>();
            foreach (var entry in entries)
            {
                if (entry == null)
                {
                    throw new ArgumentException("entries must not contain null", nameof(entries));
                }

                var key = keyOf(entry);
                if (!SpecGuard.IsFinite(key))
                {
                    throw new ArgumentException(
                        "entry " + written.Count.ToString(CultureInfo.InvariantCulture) + " has a key that is not finite", nameof(entries));
                }

                written.Add(entry);
                keys.Add(key);
            }

            var order = new int[written.Count];
            for (var i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                var byKey = keys[a].CompareTo(keys[b]);
                return byKey != 0 ? byKey : a.CompareTo(b);
            });

            var ordered = new List<T>(order.Length);
            foreach (var index in order)
            {
                ordered.Add(written[index]);
            }

            return ordered;
        }
    }
}

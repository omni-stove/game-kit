using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rts.Core
{
    // 資源の Id から量への表 (費用) を、どの Spec でも同じ断り方で写す。
    internal static class Costs
    {
        public static readonly IReadOnlyDictionary<string, int> None =
            new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(StringComparer.Ordinal));

        public static IReadOnlyDictionary<string, int> Copy(IReadOnlyDictionary<string, int> cost, string paramName)
        {
            if (cost == null)
            {
                return None;
            }

            var copy = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in cost)
            {
                copy.Add(SpecLists.Id(entry.Key, paramName), SpecGuard.NonNegative(entry.Value, paramName));
            }

            return new ReadOnlyDictionary<string, int>(copy);
        }

        public static IReadOnlyList<string> Ids(IReadOnlyList<string> ids, string paramName)
        {
            if (ids == null)
            {
                return Array.Empty<string>();
            }

            var copy = new string[ids.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = SpecLists.Id(ids[i], paramName);
                if (!seen.Add(copy[i]))
                {
                    throw new ArgumentException(paramName + " contains the id '" + copy[i] + "' twice", paramName);
                }
            }

            return Array.AsReadOnly(copy);
        }

        // float の秒に刻みの数を掛けた丸めの誤差で、ちょうどの秒が 1 刻み長くならないよう、わずかに引いてから切り上げる。
        public static int TicksFor(float seconds, int ticksPerSecond)
        {
            return Math.Max(1, (int)Math.Ceiling((seconds * (double)ticksPerSecond) - 1e-6));
        }
    }
}

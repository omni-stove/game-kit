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
    }
}

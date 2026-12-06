using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    internal static class BattleSpecParts
    {
        // 同じ属性を 2 度書くと、どちらの倍率が効くかを読み手が取り違えるので断る。
        public static IReadOnlyList<ElementRate> Rates(IReadOnlyList<ElementRate> rates, string paramName)
        {
            return rates == null
                ? Array.AsReadOnly(Array.Empty<ElementRate>())
                : Array.AsReadOnly(SpecLists.UniqueById(rates, r => r.ElementId, paramName));
        }

        public static float RateOf(IReadOnlyList<ElementRate> rates, string elementId)
        {
            if (string.IsNullOrEmpty(elementId))
            {
                return 1f;
            }

            return SpecLists.FindById(rates, r => r.ElementId, elementId)?.Rate ?? 1f;
        }
    }
}

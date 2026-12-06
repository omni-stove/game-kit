using System;
using System.Globalization;

namespace Rts.Core
{
    // AI の値が内容と経済に合うかを確かめる。
    // AiJson は読んだ時点でファイルの場所を添えて断るのに使い、EnemyAi はコードで組んだ値を同じ決まりで確かめるのに使う。
    public static class AiCheck
    {
        // 合わなければ、AI の値の中の項目のパスと誤りを返す。合えば null。
        public static MapCheck.Problem Find(AiSpec ai, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings)
        {
            if (ai == null)
            {
                throw new ArgumentNullException(nameof(ai));
            }

            for (var i = 0; i < ai.Difficulties.All.Count; i++)
            {
                var problem = Find(ai.Difficulties.All[i], units, buildings, null);
                if (problem != null)
                {
                    return new MapCheck.Problem(Element(AiJson.DifficultiesItem, i) + "." + problem.Path, problem.Message);
                }
            }

            return null;
        }

        // economy を渡すと、建てる順番と作る比の Id が経済で建てられ・作れるかも確かめる。
        public static MapCheck.Problem Find(
            AiDifficultySpec difficulty, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings, RtsEconomySpec economy)
        {
            if (difficulty == null)
            {
                throw new ArgumentNullException(nameof(difficulty));
            }

            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            for (var i = 0; i < difficulty.BuildOrder.Count; i++)
            {
                var id = difficulty.BuildOrder[i];
                if (!buildings.Contains(id))
                {
                    return new MapCheck.Problem(Element(AiJson.BuildOrderItem, i), Unknown(id, buildings));
                }

                if (economy != null && !economy.TryFindBuilding(id, out _))
                {
                    return new MapCheck.Problem(Element(AiJson.BuildOrderItem, i), "'" + id + "' is not in the economy buildings, so no worker can build it");
                }
            }

            for (var i = 0; i < difficulty.UnitMix.Count; i++)
            {
                var id = difficulty.UnitMix[i].UnitId;
                if (!units.Contains(id))
                {
                    return new MapCheck.Problem(Element(AiJson.UnitMixItem, i) + "." + AiJson.UnitIdItem, Unknown(id, units));
                }

                if (economy != null && !economy.TryFindUnit(id, out _))
                {
                    return new MapCheck.Problem(
                        Element(AiJson.UnitMixItem, i) + "." + AiJson.UnitIdItem, "'" + id + "' is not in the economy units, so no building can produce it");
                }
            }

            if (difficulty.ScoutUnitId.Length > 0 && !units.Contains(difficulty.ScoutUnitId))
            {
                return new MapCheck.Problem(AiJson.ScoutUnitIdItem, Unknown(difficulty.ScoutUnitId, units));
            }

            return null;
        }

        private static string Element(string path, int index)
        {
            return path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }

        private static string Unknown<T>(string id, Catalog<T> catalog)
            where T : class
        {
            return "'" + id + "' is not in the " + catalog.What + " (known: " + string.Join(", ", RtsJson.IdsOf(catalog)) + ")";
        }
    }
}

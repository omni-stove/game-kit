using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Rts.Core
{
    // 経済の値が内容の一覧 (資源・ユニット・建物) と合うかを確かめる。
    // EconomyJson は読んだ時点でファイルの場所を添えて断るのに使い、RtsEconomy はコードで組んだ値を同じ決まりで確かめるのに使う。
    public static class EconomyCheck
    {
        // 誤りの File に入れる、経済の値の呼び名。
        public const string File = "economy";

        // 合わなければ、経済の中の項目のパス (Item) と誤り (Problem) を返す。合えば null。
        public static ContentReferenceProblem Find(
            RtsEconomySpec economy, IdTable<ResourceSpec> resources, IdTable<UnitSpec> units, IdTable<BuildingSpec> buildings)
        {
            if (economy == null)
            {
                throw new ArgumentNullException(nameof(economy));
            }

            _ = resources ?? throw new ArgumentNullException(nameof(resources));
            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            for (var i = 0; i < economy.Workers.Count; i++)
            {
                var worker = economy.Workers[i];
                if (!units.Contains(worker.UnitId))
                {
                    return Problem(PathOf(EconomyJson.WorkersItem, i, EconomyJson.UnitIdItem), RtsJson.Unknown(worker.UnitId, units));
                }
            }

            for (var i = 0; i < economy.Units.Count; i++)
            {
                var unit = economy.Units[i];
                if (!units.Contains(unit.UnitId))
                {
                    return Problem(PathOf(EconomyJson.UnitsItem, i, EconomyJson.UnitIdItem), RtsJson.Unknown(unit.UnitId, units));
                }

                var problem = CheckCost(unit.Cost, PathOf(EconomyJson.UnitsItem, i, EconomyJson.CostItem), resources)
                    ?? CheckIds(unit.Requires, PathOf(EconomyJson.UnitsItem, i, EconomyJson.RequiresItem), buildings);
                if (problem != null)
                {
                    return problem;
                }
            }

            for (var i = 0; i < economy.Buildings.Count; i++)
            {
                var building = economy.Buildings[i];
                if (!buildings.Contains(building.BuildingId))
                {
                    return Problem(PathOf(EconomyJson.BuildingsItem, i, EconomyJson.BuildingIdItem), RtsJson.Unknown(building.BuildingId, buildings));
                }

                var problem = CheckCost(building.Cost, PathOf(EconomyJson.BuildingsItem, i, EconomyJson.CostItem), resources)
                    ?? CheckIds(building.Requires, PathOf(EconomyJson.BuildingsItem, i, EconomyJson.RequiresItem), buildings);
                if (problem != null)
                {
                    return problem;
                }

                // 作れるユニットは、費用と時間を決めた units の中から選ばせる。値の無いユニットを列に入れられないようにするため。
                var produces = PathOf(EconomyJson.BuildingsItem, i, EconomyJson.ProducesItem);
                for (var p = 0; p < building.Produces.Count; p++)
                {
                    if (!economy.TryFindUnit(building.Produces[p], out _))
                    {
                        return Problem(Element(produces, p), "'" + building.Produces[p] + "' is not in the economy units, which give its cost and time");
                    }
                }
            }

            return null;
        }

        private static ContentReferenceProblem CheckCost(IReadOnlyDictionary<string, int> cost, string path, IdTable<ResourceSpec> resources)
        {
            foreach (var entry in cost)
            {
                if (!resources.Contains(entry.Key))
                {
                    return Problem(path + "." + entry.Key, RtsJson.Unknown(entry.Key, resources));
                }
            }

            return null;
        }

        private static ContentReferenceProblem CheckIds(IReadOnlyList<string> ids, string path, IdTable<BuildingSpec> buildings)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                if (!buildings.Contains(ids[i]))
                {
                    return Problem(Element(path, i), RtsJson.Unknown(ids[i], buildings));
                }
            }

            return null;
        }

        private static ContentReferenceProblem Problem(string path, string message)
        {
            return new ContentReferenceProblem(File, path, message);
        }

        private static string PathOf(string arrayName, int index, string item)
        {
            return Element(arrayName, index) + "." + item;
        }

        private static string Element(string path, int index)
        {
            return path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }
    }
}

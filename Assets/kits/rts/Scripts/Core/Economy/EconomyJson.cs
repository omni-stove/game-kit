using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class EconomyJson
    {
        public const string MaxPopulationItem = "maxPopulation";
        public const string SearchRadiusItem = "searchRadius";
        public const string RallyOrderKindItem = "rallyOrderKind";
        public const string WorkersItem = "workers";
        public const string UnitsItem = "units";
        public const string BuildingsItem = "buildings";

        public const string UnitIdItem = "unitId";
        public const string BuildingIdItem = "buildingId";
        public const string CarryItem = "carry";
        public const string GatherSecondsItem = "gatherSeconds";
        public const string CostItem = "cost";
        public const string SecondsItem = "seconds";
        public const string PopulationItem = "population";
        public const string RequiresItem = "requires";
        public const string QueueLengthItem = "queueLength";
        public const string ProducesItem = "produces";
        public const string DropOffItem = "dropOff";

        private const string _kind = "rts economy JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            MaxPopulationItem, SearchRadiusItem, RallyOrderKindItem, WorkersItem, UnitsItem, BuildingsItem,
        };

        public static IReadOnlyList<string> WorkerItemNames { get; } = new[] { UnitIdItem, CarryItem, GatherSecondsItem };

        public static IReadOnlyList<string> UnitItemNames { get; } = new[] { UnitIdItem, CostItem, SecondsItem, PopulationItem, RequiresItem };

        public static IReadOnlyList<string> BuildingItemNames { get; } = new[]
        {
            BuildingIdItem, CostItem, SecondsItem, QueueLengthItem, ProducesItem, PopulationItem, DropOffItem, RequiresItem,
        };

        // 資源・ユニット・建物の一覧を受け取り、知らない Id をこのファイルの場所を添えて断る。一覧の項目を書かなければ既定の一覧を使い、空の配列は「無し」と読む。
        public static RtsEconomySpec Parse(
            string text, string sourceName, Catalog<ResourceSpec> resources, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings)
        {
            _ = resources ?? throw new ArgumentNullException(nameof(resources));
            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var maxPopulation = fields.ReadInt(MaxPopulationItem, RtsEconomySpec.DefaultMaxPopulation);
                var searchRadius = fields.ReadFloat(SearchRadiusItem, RtsEconomySpec.DefaultSearchRadius);
                var rallyOrderKind = fields.ReadString(RallyOrderKindItem, RtsEconomySpec.DefaultRallyOrderKind);
                var workers = SpecJsonReader.ReadList(fields, WorkersItem, WorkerItemNames, ReadWorker);
                var unitList = SpecJsonReader.ReadList(fields, UnitsItem, UnitItemNames, ReadUnit);
                var buildingList = SpecJsonReader.ReadList(fields, BuildingsItem, BuildingItemNames, ReadBuilding);
                CheckUnique(fields, WorkersItem, UnitIdItem, workers, worker => worker.UnitId);
                CheckUnique(fields, UnitsItem, UnitIdItem, unitList, unit => unit.UnitId);
                CheckUnique(fields, BuildingsItem, BuildingIdItem, buildingList, building => building.BuildingId);

                var spec = SpecJsonReader.Build(
                    fields, ItemNames, () => new RtsEconomySpec(maxPopulation, searchRadius, rallyOrderKind, workers, unitList, buildingList));
                var problem = EconomyCheck.Find(spec, resources, units, buildings);
                if (problem != null)
                {
                    throw fields.Rejected(fields.ItemPath(problem.Path), problem.Message);
                }

                return spec;
            });
        }

        // 読めなければ既定値に戻し、既定値も内容に合わなければ何もしない経済に戻す。調整値の誤りで遊べなくならないよう止めずに続け、誤りは problems に残す。
        public static RtsEconomySpec Read(Source source, Content content, ICollection<string> problems)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = problems ?? throw new ArgumentNullException(nameof(problems));

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
            }
            else
            {
                try
                {
                    return Parse(source.Text, source.Name, content.Resources, content.Units, content.Buildings);
                }
                catch (TuningJsonException e)
                {
                    problems.Add(Log.SourceRejected(e.Message));
                }
            }

            var problem = EconomyCheck.Find(RtsEconomySpec.Default, content.Resources, content.Units, content.Buildings);
            if (problem == null)
            {
                return RtsEconomySpec.Default;
            }

            problems.Add(EconomyLog.DefaultsUnfit(problem.Path + ": " + problem.Message));
            return RtsEconomySpec.Empty;
        }

        private static WorkerSpec ReadWorker(ServerDataJson.Fields fields)
        {
            return new WorkerSpec(
                SpecJsonReader.RequireText(fields, UnitIdItem).Trim(),
                fields.ReadInt(CarryItem, WorkerSpec.DefaultCarry),
                fields.ReadFloat(GatherSecondsItem, WorkerSpec.DefaultGatherSeconds));
        }

        private static UnitEconomySpec ReadUnit(ServerDataJson.Fields fields)
        {
            return new UnitEconomySpec(
                SpecJsonReader.RequireText(fields, UnitIdItem).Trim(),
                ReadCost(fields),
                fields.ReadFloat(SecondsItem, UnitRtsEconomySpec.DefaultSeconds),
                fields.ReadInt(PopulationItem, UnitRtsEconomySpec.DefaultPopulation),
                SpecJsonReader.ReadStrings(fields, RequiresItem));
        }

        private static BuildingEconomySpec ReadBuilding(ServerDataJson.Fields fields)
        {
            return new BuildingEconomySpec(
                SpecJsonReader.RequireText(fields, BuildingIdItem).Trim(),
                ReadCost(fields),
                fields.ReadFloat(SecondsItem, BuildingRtsEconomySpec.DefaultSeconds),
                fields.ReadInt(QueueLengthItem, BuildingRtsEconomySpec.DefaultQueueLength),
                SpecJsonReader.ReadStrings(fields, ProducesItem),
                fields.ReadInt(PopulationItem, BuildingRtsEconomySpec.DefaultPopulation),
                fields.ReadBool(DropOffItem, BuildingRtsEconomySpec.DefaultDropOff),
                SpecJsonReader.ReadStrings(fields, RequiresItem));
        }

        // 鍵が資源の Id なので、項目名の決まった Fields ではなく、生の鍵を 1 つずつ読む。資源の一覧と合うかは EconomyCheck が確かめる。
        private static Dictionary<string, int> ReadCost(ServerDataJson.Fields fields)
        {
            var node = fields.Find(CostItem);
            if (node == null)
            {
                return null;
            }

            var item = fields.ItemPath(CostItem);
            if (node.Kind != JsonNodeKind.Object)
            {
                throw fields.Invalid(item, node, "must be an object from a resource id to a whole number, but is " + node.Describe());
            }

            var cost = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var member in node.Members)
            {
                var path = item + "." + member.Key;
                var amount = fields.ToInt(path, member.Value);
                if (amount < 0)
                {
                    throw fields.Invalid(path, member.Value, "must not be negative");
                }

                cost.Add(member.Key, amount);
            }

            return cost;
        }

        // Id の重なりは、2 つ目の要素の Id を場所として断る。RtsEconomySpec に任せると、どの要素かが分からなくなるため。
        private static void CheckUnique<T>(ServerDataJson.Fields fields, string arrayName, string idItem, List<T> items, Func<T, string> idOf)
        {
            if (items == null)
            {
                return;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
            {
                var id = idOf(items[i]);
                if (!ids.Add(id))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + idItem, "id '" + id + "' is used by more than one entry of " + arrayName);
                }
            }
        }
    }
}

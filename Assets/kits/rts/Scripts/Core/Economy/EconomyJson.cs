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
            string text, string sourceName, IdTable<ResourceSpec> resources, IdTable<UnitSpec> units, IdTable<BuildingSpec> buildings)
        {
            _ = resources ?? throw new ArgumentNullException(nameof(resources));
            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var maxPopulation = fields.ReadInt(MaxPopulationItem, RtsEconomySpec.DefaultMaxPopulation);
                var searchRadius = fields.ReadFloat(SearchRadiusItem, RtsEconomySpec.DefaultSearchRadius);
                var rallyOrderKind = fields.ReadString(RallyOrderKindItem, RtsEconomySpec.DefaultRallyOrderKind);
                var workers = RtsJson.ReadUniqueList(fields, WorkersItem, UnitIdItem, WorkerItemNames, ReadWorker, worker => worker.UnitId);
                var unitList = RtsJson.ReadUniqueList(fields, UnitsItem, UnitIdItem, UnitItemNames, ReadUnit, unit => unit.UnitId);
                var buildingList = RtsJson.ReadUniqueList(fields, BuildingsItem, BuildingIdItem, BuildingItemNames, ReadBuilding, building => building.BuildingId);

                var spec = SpecJsonReader.Build(
                    fields, ItemNames, () => new RtsEconomySpec(maxPopulation, searchRadius, rallyOrderKind, workers, unitList, buildingList));
                var problem = EconomyCheck.Find(spec, resources, units, buildings);
                if (problem != null)
                {
                    throw fields.Rejected(fields.ItemPath(problem.Item), problem.Problem);
                }

                return spec;
            });
        }

        // 読めなければ既定値に戻し、既定値も内容に合わなければ何もしない経済に戻す。調整値の誤りで遊べなくならないよう止めずに続け、誤りは problems に残す。
        public static RtsEconomySpec Read(ContentSource source, Content content, ICollection<string> problems)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = problems ?? throw new ArgumentNullException(nameof(problems));

            var spec = ContentSourceReader.ReadOr<RtsEconomySpec>(
                source, (text, name) => Parse(text, name, content.Resources, content.Units, content.Buildings), null, Log.Tag, problems);
            if (spec != null)
            {
                return spec;
            }

            var problem = EconomyCheck.Find(RtsEconomySpec.Default, content.Resources, content.Units, content.Buildings);
            if (problem == null)
            {
                return RtsEconomySpec.Default;
            }

            problems.Add(EconomyLog.DefaultsUnfit(problem.Item + ": " + problem.Problem));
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
                fields.ReadFloat(SecondsItem, UnitEconomySpec.DefaultSeconds),
                fields.ReadInt(PopulationItem, UnitEconomySpec.DefaultPopulation),
                SpecJsonReader.ReadStrings(fields, RequiresItem));
        }

        private static BuildingEconomySpec ReadBuilding(ServerDataJson.Fields fields)
        {
            return new BuildingEconomySpec(
                SpecJsonReader.RequireText(fields, BuildingIdItem).Trim(),
                ReadCost(fields),
                fields.ReadFloat(SecondsItem, BuildingEconomySpec.DefaultSeconds),
                fields.ReadInt(QueueLengthItem, BuildingEconomySpec.DefaultQueueLength),
                SpecJsonReader.ReadStrings(fields, ProducesItem),
                fields.ReadInt(PopulationItem, BuildingEconomySpec.DefaultPopulation),
                fields.ReadBool(DropOffItem, BuildingEconomySpec.DefaultDropOff),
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
    }
}

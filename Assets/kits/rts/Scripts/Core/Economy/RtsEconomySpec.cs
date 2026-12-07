using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rts.Core
{
    // 資源・建設・生産・技術の値。ユニットや建物の体の値 (UnitSpec・BuildingSpec) とは別に、経済を足す仕組みが自分で持つ。
    // 名前に Rts を付けるのは、GameKit.Core の EconomySpec と両方の名前空間を使うファイルで取り違えないため。
    public sealed class RtsEconomySpec
    {
        public const int DefaultMaxPopulation = 100;
        public const float DefaultSearchRadius = 10f;
        public const string DefaultRallyOrderKind = "move";

        public const int DefaultWorkerCost = 50;
        public const int DefaultSoldierCost = 100;
        public const int DefaultArcherOreCost = 75;
        public const int DefaultArcherWoodCost = 50;
        public const int DefaultRiderOreCost = 125;
        public const int DefaultRiderWoodCost = 75;
        public const int DefaultHeadquartersCost = 400;
        public const int DefaultBarracksCost = 150;
        public const int DefaultHeadquartersPopulation = 10;

        // 静的な値は書いた順に作られるので、既定の一覧を Default より前に置く。
        private static readonly string[] _headquartersProduces = { UnitSpec.WorkerId };
        private static readonly string[] _barracksProduces = { UnitSpec.SoldierId, UnitSpec.ArcherId, UnitSpec.RiderId };
        private static readonly string[] _barracksRequires = { BuildingSpec.HeadquartersId };

        private static readonly WorkerSpec[] _defaultWorkers = { new WorkerSpec(UnitSpec.WorkerId) };

        private static readonly UnitEconomySpec[] _defaultUnits =
        {
            new UnitEconomySpec(UnitSpec.WorkerId, Cost(DefaultWorkerCost), seconds: 10f),
            new UnitEconomySpec(UnitSpec.SoldierId, Cost(DefaultSoldierCost), seconds: 15f),
            new UnitEconomySpec(UnitSpec.ArcherId, Cost(DefaultArcherOreCost, DefaultArcherWoodCost), seconds: 15f),
            new UnitEconomySpec(UnitSpec.RiderId, Cost(DefaultRiderOreCost, DefaultRiderWoodCost), seconds: 20f),
        };

        private static readonly BuildingEconomySpec[] _defaultBuildings =
        {
            new BuildingEconomySpec(
                BuildingSpec.HeadquartersId,
                Cost(DefaultHeadquartersCost),
                seconds: 60f,
                produces: _headquartersProduces,
                population: DefaultHeadquartersPopulation,
                dropOff: true),
            new BuildingEconomySpec(
                BuildingSpec.BarracksId,
                Cost(DefaultBarracksCost),
                seconds: 30f,
                produces: _barracksProduces,
                requires: _barracksRequires),
        };

        private readonly Dictionary<string, WorkerSpec> _workers = new Dictionary<string, WorkerSpec>(StringComparer.Ordinal);
        private readonly Dictionary<string, UnitEconomySpec> _units = new Dictionary<string, UnitEconomySpec>(StringComparer.Ordinal);
        private readonly Dictionary<string, BuildingEconomySpec> _buildings = new Dictionary<string, BuildingEconomySpec>(StringComparer.Ordinal);

        public RtsEconomySpec(
            int maxPopulation = DefaultMaxPopulation,
            float searchRadius = DefaultSearchRadius,
            string rallyOrderKind = DefaultRallyOrderKind,
            IReadOnlyList<WorkerSpec> workers = null,
            IReadOnlyList<UnitEconomySpec> units = null,
            IReadOnlyList<BuildingEconomySpec> buildings = null)
        {
            MaxPopulation = SpecGuard.NonNegative(maxPopulation, nameof(maxPopulation));
            SearchRadius = SpecGuard.NonNegativeFinite(searchRadius, nameof(searchRadius));
            RallyOrderKind = SpecGuard.ReferenceId(rallyOrderKind);
            Workers = Fill(workers ?? DefaultWorkers, worker => worker.UnitId, _workers, nameof(workers));
            Units = Fill(units ?? DefaultUnits, unit => unit.UnitId, _units, nameof(units));
            Buildings = Fill(buildings ?? DefaultBuildings, building => building.BuildingId, _buildings, nameof(buildings));
        }

        public static IReadOnlyList<WorkerSpec> DefaultWorkers { get; } = Array.AsReadOnly(_defaultWorkers);

        public static IReadOnlyList<UnitEconomySpec> DefaultUnits { get; } = Array.AsReadOnly(_defaultUnits);

        public static IReadOnlyList<BuildingEconomySpec> DefaultBuildings { get; } = Array.AsReadOnly(_defaultBuildings);

        public static RtsEconomySpec Default { get; } = new RtsEconomySpec();

        // 何も採れず、建てられず、作れない経済。内容に合う経済が無いときの最後の受け皿にする。
        public static RtsEconomySpec Empty { get; } = new RtsEconomySpec(
            workers: Array.Empty<WorkerSpec>(), units: Array.Empty<UnitEconomySpec>(), buildings: Array.Empty<BuildingEconomySpec>());

        // 建物が人口の上限をいくら足しても、これを超えない。
        public int MaxPopulation { get; }

        // 置き場が尽きたとき、作業員が次の置き場を探す、尽きた置き場からの距離 (マス)。
        public float SearchRadius { get; }

        // 作ったユニットを集合地点へ向かわせる命令の種類の Id。試合に登録されていなければ、作った場所に留める。空なら向かわせない。
        public string RallyOrderKind { get; }

        public IReadOnlyList<WorkerSpec> Workers { get; }

        public IReadOnlyList<UnitEconomySpec> Units { get; }

        public IReadOnlyList<BuildingEconomySpec> Buildings { get; }

        public bool TryFindWorker(string unitId, out WorkerSpec worker)
        {
            worker = null;
            return unitId != null && _workers.TryGetValue(unitId, out worker);
        }

        public bool TryFindUnit(string unitId, out UnitEconomySpec unit)
        {
            unit = null;
            return unitId != null && _units.TryGetValue(unitId, out unit);
        }

        public bool TryFindBuilding(string buildingId, out BuildingEconomySpec building)
        {
            building = null;
            return buildingId != null && _buildings.TryGetValue(buildingId, out building);
        }

        private static Dictionary<string, int> Cost(int ore)
        {
            return new Dictionary<string, int>(StringComparer.Ordinal) { { ResourceSpec.OreId, ore } };
        }

        private static Dictionary<string, int> Cost(int ore, int wood)
        {
            return new Dictionary<string, int>(StringComparer.Ordinal) { { ResourceSpec.OreId, ore }, { ResourceSpec.WoodId, wood } };
        }

        private static ReadOnlyCollection<T> Fill<T>(IReadOnlyList<T> items, Func<T, string> idOf, Dictionary<string, T> byId, string paramName)
            where T : class
        {
            var copy = SpecLists.UniqueById(items, idOf, paramName);
            foreach (var item in copy)
            {
                byId.Add(idOf(item), item);
            }

            return Array.AsReadOnly(copy);
        }
    }
}

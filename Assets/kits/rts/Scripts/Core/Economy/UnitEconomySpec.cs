using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // ユニットを作る費用・時間・人口と、作る前に要る建物。
    public sealed class UnitEconomySpec
    {
        public const float DefaultSeconds = 10f;
        public const int DefaultPopulation = 1;

        public UnitEconomySpec(
            string unitId,
            IReadOnlyDictionary<string, int> cost = null,
            float seconds = DefaultSeconds,
            int population = DefaultPopulation,
            IReadOnlyList<string> requires = null)
        {
            UnitId = SpecLists.Id(unitId, nameof(unitId));
            Cost = Costs.Copy(cost, nameof(cost));
            Seconds = SpecGuard.PositiveFinite(seconds, nameof(seconds));
            Population = SpecGuard.NonNegative(population, nameof(population));
            Requires = SpecLists.UniqueIds(requires, nameof(requires));
        }

        public string UnitId { get; }

        // 列に入れたときに払う資源。
        public IReadOnlyDictionary<string, int> Cost { get; }

        public float Seconds { get; }

        // 生きている間と、列に入っている間に使う人口。
        public int Population { get; }

        // 陣営が 1 つずつ、建て終えた形で持っていなければ作れない建物の Id。
        public IReadOnlyList<string> Requires { get; }
    }
}

using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 建物を建てる費用・時間と、建て終えた後の働き (生産・人口・資源の受け取り)、建てる前に要る建物。
    public sealed class BuildingEconomySpec
    {
        public const float DefaultSeconds = 30f;
        public const int DefaultQueueLength = 5;
        public const int DefaultPopulation = 0;
        public const bool DefaultDropOff = false;

        public BuildingEconomySpec(
            string buildingId,
            IReadOnlyDictionary<string, int> cost = null,
            float seconds = DefaultSeconds,
            int queueLength = DefaultQueueLength,
            IReadOnlyList<string> produces = null,
            int population = DefaultPopulation,
            bool dropOff = DefaultDropOff,
            IReadOnlyList<string> requires = null)
        {
            BuildingId = SpecLists.Id(buildingId, nameof(buildingId));
            Cost = Costs.Copy(cost, nameof(cost));
            Seconds = SpecGuard.PositiveFinite(seconds, nameof(seconds));
            QueueLength = SpecGuard.AtLeast(queueLength, 1, nameof(queueLength));
            Produces = SpecLists.UniqueIds(produces, nameof(produces));
            Population = SpecGuard.NonNegative(population, nameof(population));
            DropOff = dropOff;
            Requires = SpecLists.UniqueIds(requires, nameof(requires));
        }

        public string BuildingId { get; }

        // 作業員が置いたときに払う資源。
        public IReadOnlyDictionary<string, int> Cost { get; }

        // 作業員 1 人で建て終えるまでの秒。人数が増えると、その分だけ早く終わる。
        public float Seconds { get; }

        // 生産の列に入れられる数。今作っているものも含む。
        public int QueueLength { get; }

        // この建物で作れるユニットの Id。
        public IReadOnlyList<string> Produces { get; }

        // 建て終えた後に、陣営の人口の上限へ足す数。
        public int Population { get; }

        // 作業員が採った資源を持ち込める建物。
        public bool DropOff { get; }

        // 陣営が 1 つずつ、建て終えた形で持っていなければ建てられない建物の Id。
        public IReadOnlyList<string> Requires { get; }
    }
}

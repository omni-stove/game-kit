using System.Collections.Generic;

namespace GameKit.Core
{
    // 周回をまたいで点で開けるもの。開けた後に何が変わるかは、報酬の候補と部屋の種類が Id で参照し、残りはゲームが Id から決める。
    public sealed class RunUnlock
    {
        public const int DefaultCost = 0;

        public RunUnlock(string id, int cost = DefaultCost, IReadOnlyList<string> requires = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Cost = SpecGuard.NonNegative(cost, nameof(cost));
            Requires = SpecLists.UniqueIds(requires, nameof(requires));
        }

        public string Id { get; }

        public int Cost { get; }

        // どれも開けていれば開けられる。
        public IReadOnlyList<string> Requires { get; }
    }
}

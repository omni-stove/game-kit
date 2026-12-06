using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 試合を始めるときに選ぶもの。同じ内容・同じ setup・同じ命令の並びなら、試合は同じ結果になる。
    public sealed class MatchSetup
    {
        public MatchSetup(
            string mapId = null,
            int seed = 0,
            OrderKinds orders = null,
            DefeatKinds defeats = null,
            IReadOnlyList<IMatchSystem> systems = null)
        {
            MapId = mapId;
            Seed = seed;
            Orders = orders ?? new OrderKinds();
            Defeats = defeats ?? DefeatKinds.Standard();
            var list = new List<IMatchSystem>();
            foreach (var system in systems ?? Array.Empty<IMatchSystem>())
            {
                list.Add(system ?? throw new ArgumentException(nameof(systems) + " must not contain null", nameof(systems)));
            }

            Systems = list.AsReadOnly();
        }

        // null なら内容の最初のマップ。
        public string MapId { get; }

        public int Seed { get; }

        public OrderKinds Orders { get; }

        public DefeatKinds Defeats { get; }

        public IReadOnlyList<IMatchSystem> Systems { get; }
    }
}

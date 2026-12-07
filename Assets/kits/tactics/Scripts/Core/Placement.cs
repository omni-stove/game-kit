using System;
using GameKit.Core;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 地図に置くユニット 1 体。種類は Id だけで持ち、目録にあるかは Content が確かめる。
    public sealed class Placement
    {
        public Placement(string unitId, Faction team, Cell cell)
        {
            UnitId = SpecGuard.ReferenceId(unitId);
            if (UnitId.Length == 0)
            {
                throw new ArgumentException("unitId must not be empty", nameof(unitId));
            }

            Team = SpecGuard.Defined(team, nameof(team));
            Cell = cell;
        }

        public string UnitId { get; }

        public Faction Team { get; }

        public Cell Cell { get; }
    }
}

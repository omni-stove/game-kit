using System;
using GameKit.Core;

namespace Tactics.Core
{
    // 地図に置くユニット 1 体。種類は Id だけで持ち、目録にあるかは TacticsContent が確かめる。
    public sealed class TacticsPlacement
    {
        public TacticsPlacement(string unitId, TacticsTeam team, TacticsCell cell)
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

        public TacticsTeam Team { get; }

        public TacticsCell Cell { get; }
    }
}

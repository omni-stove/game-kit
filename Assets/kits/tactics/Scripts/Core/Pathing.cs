using System;
using System.Collections.Generic;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 盤の地形と陣営から、CellReach に通れるマス・移動コスト・止まれるマスを渡す。
    public static class Pathing
    {
        public static MoveRange Reachable(Board board, Unit mover, IEnumerable<Unit> units)
        {
            if (mover == null)
            {
                throw new ArgumentNullException(nameof(mover));
            }

            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            var occupied = new Dictionary<Cell, Faction>();
            foreach (var unit in units)
            {
                if (unit == null)
                {
                    throw new ArgumentException("units must not contain null", nameof(units));
                }

                if (unit != mover && !unit.IsDead)
                {
                    occupied[unit.Cell] = unit.Team;
                }
            }

            return Reachable(board, mover.Cell, mover.Kind.Move, mover.Team, occupied);
        }

        // occupied は生きているユニットのマスと陣営。team と違う陣営のマスは通れず、同じ陣営のマスは通れるが止まれない。
        public static MoveRange Reachable(
            Board board,
            Cell origin,
            int move,
            Faction team,
            IReadOnlyDictionary<Cell, Faction> occupied)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (occupied == null)
            {
                throw new ArgumentNullException(nameof(occupied));
            }

            if (move < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(move), move, "move must not be negative");
            }

            if (!board.Contains(origin))
            {
                throw new ArgumentOutOfRangeException(nameof(origin), origin, "the origin is outside the board");
            }

            return CellReach.Find(
                board.Width,
                board.Height,
                origin,
                move,
                cell => board.IsPassable(cell) && (!occupied.TryGetValue(cell, out var other) || other == team),
                board.MoveCost,
                cell => !occupied.ContainsKey(cell));
        }
    }
}

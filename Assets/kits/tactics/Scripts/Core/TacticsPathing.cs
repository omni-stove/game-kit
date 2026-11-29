using System;
using System.Collections.Generic;

namespace Tactics.Core
{
    // 地形ごとに移動コストが違うので、歩数で広げる幅優先ではなくダイクストラで探す。
    public static class TacticsPathing
    {
        // 上・右・下・左の順に隣を見る。同じコストで着ける経路が 2 つあるとき、毎回同じ方を選ぶため。
        private static readonly TacticsCell[] _directions =
        {
            new TacticsCell(0, -1),
            new TacticsCell(1, 0),
            new TacticsCell(0, 1),
            new TacticsCell(-1, 0),
        };

        private static readonly IComparer<Open> _openOrder = Comparer<Open>.Create(CompareOpen);

        public static TacticsRange Reachable(TacticsBoard board, TacticsUnit mover, IEnumerable<TacticsUnit> units)
        {
            if (mover == null)
            {
                throw new ArgumentNullException(nameof(mover));
            }

            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            var occupied = new Dictionary<TacticsCell, TacticsTeam>();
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
        public static TacticsRange Reachable(
            TacticsBoard board,
            TacticsCell origin,
            int move,
            TacticsTeam team,
            IReadOnlyDictionary<TacticsCell, TacticsTeam> occupied)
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

            var steps = new Dictionary<TacticsCell, TacticsStep> { { origin, new TacticsStep(0, origin) } };
            var open = new SortedSet<Open>(_openOrder) { new Open(0, origin) };
            while (open.Count > 0)
            {
                var current = open.Min;
                open.Remove(current);
                foreach (var direction in _directions)
                {
                    var next = new TacticsCell(current.Cell.X + direction.X, current.Cell.Y + direction.Y);
                    if (!board.IsPassable(next))
                    {
                        continue;
                    }

                    if (occupied.TryGetValue(next, out var other) && other != team)
                    {
                        continue;
                    }

                    var cost = current.Cost + board.MoveCost(next);
                    if (cost > move)
                    {
                        continue;
                    }

                    // 同じコストでは置き換えない。先に取り出したマスを 1 つ前のマスに残し、経路を決まったものにするため。
                    if (steps.TryGetValue(next, out var known))
                    {
                        if (cost >= known.Cost)
                        {
                            continue;
                        }

                        open.Remove(new Open(known.Cost, next));
                    }

                    steps[next] = new TacticsStep(cost, current.Cell);
                    open.Add(new Open(cost, next));
                }
            }

            var stops = new List<TacticsCell>();
            foreach (var cell in steps.Keys)
            {
                if (cell == origin || !occupied.ContainsKey(cell))
                {
                    stops.Add(cell);
                }
            }

            stops.Sort(CompareCells);
            return new TacticsRange(origin, steps, stops);
        }

        private static int CompareOpen(Open a, Open b)
        {
            var byCost = a.Cost.CompareTo(b.Cost);
            return byCost != 0 ? byCost : CompareCells(a.Cell, b.Cell);
        }

        private static int CompareCells(TacticsCell a, TacticsCell b)
        {
            var byRow = a.Y.CompareTo(b.Y);
            return byRow != 0 ? byRow : a.X.CompareTo(b.X);
        }

        private readonly struct Open
        {
            public Open(int cost, TacticsCell cell)
            {
                Cost = cost;
                Cell = cell;
            }

            public int Cost { get; }

            public TacticsCell Cell { get; }
        }
    }
}

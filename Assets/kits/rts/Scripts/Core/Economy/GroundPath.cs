using System;
using System.Collections.Generic;

namespace Rts.Core
{
    internal enum WalkResult
    {
        Moving,
        Arrived,
        Blocked,
    }

    // 作業員が置き場・建物の隣まで歩く道。移動の命令が来るまで、経済の命令が自分で歩くための最小のもの。
    // 同じ試合を同じ結果にするため、隣のマスは決まった順で調べ、斜めは角の両側が通れるときだけ抜ける。
    internal static class GroundPath
    {
        private static readonly int[] _dx = { 0, 1, 0, -1, 1, 1, -1, -1 };
        private static readonly int[] _dy = { -1, 0, 1, 0, -1, 1, 1, -1 };

        // 長方形 (建物の占めるマスや置き場のマス) に辺か角で接する、通れるマス。
        public static Func<Cell, bool> Beside(Game game, Cell origin, int width, int height)
        {
            return cell =>
            {
                var dx = cell.X < origin.X ? origin.X - cell.X : cell.X - (origin.X + width - 1);
                var dy = cell.Y < origin.Y ? origin.Y - cell.Y : cell.Y - (origin.Y + height - 1);
                var outside = dx > 0 || dy > 0;
                return outside && dx <= 1 && dy <= 1 && game.IsOpen(cell);
            };
        }

        // start の次のマスから、いちばん近い goal のマスまで。start が goal なら空、行けなければ null。
        public static List<Cell> Find(Game game, Cell start, Func<Cell, bool> isGoal)
        {
            if (isGoal(start))
            {
                return new List<Cell>();
            }

            var grid = game.Grid;
            if (!grid.Contains(start))
            {
                return null;
            }

            var cameFrom = new int[grid.Width * grid.Height];
            for (var i = 0; i < cameFrom.Length; i++)
            {
                cameFrom[i] = -1;
            }

            var startIndex = Index(grid, start);
            cameFrom[startIndex] = startIndex;
            var queue = new Queue<Cell>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (var d = 0; d < _dx.Length; d++)
                {
                    var next = new Cell(cell.X + _dx[d], cell.Y + _dy[d]);
                    if (!game.IsOpen(next) || cameFrom[Index(grid, next)] >= 0)
                    {
                        continue;
                    }

                    if (_dx[d] != 0 && _dy[d] != 0
                        && (!game.IsOpen(new Cell(cell.X + _dx[d], cell.Y)) || !game.IsOpen(new Cell(cell.X, cell.Y + _dy[d]))))
                    {
                        continue;
                    }

                    cameFrom[Index(grid, next)] = Index(grid, cell);
                    if (isGoal(next))
                    {
                        return Trace(grid, cameFrom, startIndex, next);
                    }

                    queue.Enqueue(next);
                }
            }

            return null;
        }

        // 道が無ければ引いてから 1 刻み分歩く。行ける道が無ければ Blocked を返す。途中でふさがれたら道を捨て、次の刻みに引き直す。
        public static WalkResult Approach(Game game, Unit unit, ref List<Cell> path, Func<Cell, bool> isGoal)
        {
            if (path == null)
            {
                path = Find(game, Cell.Containing(unit.Position), isGoal);
                if (path == null)
                {
                    return WalkResult.Blocked;
                }
            }

            var result = Walk(game, unit, path);
            if (result == WalkResult.Blocked)
            {
                path = null;
                return WalkResult.Moving;
            }

            return result;
        }

        // 1 刻みに歩ける長さだけ道をたどる。道のマスが途中でふさがれたら Blocked を返し、呼ぶ側に道を引き直させる。
        public static WalkResult Walk(Game game, Unit unit, List<Cell> path)
        {
            var budget = unit.Spec.Speed * game.TickSeconds;
            while (path.Count > 0)
            {
                if (!game.IsOpen(path[0]))
                {
                    return WalkResult.Blocked;
                }

                var offset = path[0].Center - unit.Position;
                var distance = offset.Length();
                if (distance <= budget)
                {
                    unit.Position = path[0].Center;
                    budget -= distance;
                    path.RemoveAt(0);
                    continue;
                }

                unit.Position += offset * (budget / distance);
                return WalkResult.Moving;
            }

            return WalkResult.Arrived;
        }

        private static int Index(TerrainGrid grid, Cell cell)
        {
            return (cell.Y * grid.Width) + cell.X;
        }

        private static List<Cell> Trace(TerrainGrid grid, int[] cameFrom, int startIndex, Cell goal)
        {
            var path = new List<Cell>();
            var index = Index(grid, goal);
            while (index != startIndex)
            {
                path.Add(new Cell(index % grid.Width, index / grid.Width));
                index = cameFrom[index];
            }

            path.Reverse();
            return path;
        }
    }
}

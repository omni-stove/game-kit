using System;
using System.Collections.Generic;

namespace GameKit.Navigation
{
    // 8 方向に 1 マスずつ歩く道を幅優先で探す。どのマスへ入るのも同じ手間とみなす盤で、いちばん歩数の少ない道を返す。
    // 同じ盤を同じ結果にするため、隣のマスは決まった順で調べ、斜めは角の両側が通れるときだけ抜ける。
    public static class CellRoute
    {
        private static readonly int[] _dx = { 0, 1, 0, -1, 1, 1, -1, -1 };
        private static readonly int[] _dy = { -1, 0, 1, 0, -1, 1, 1, -1 };

        // 長方形 (建物の占めるマスなど) に辺か角で接する、isOpen なマス。
        public static Func<Cell, bool> Beside(Cell origin, int width, int height, Func<Cell, bool> isOpen)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "width must be positive");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be positive");
            }

            if (isOpen == null)
            {
                throw new ArgumentNullException(nameof(isOpen));
            }

            return cell =>
            {
                var dx = cell.X < origin.X ? origin.X - cell.X : cell.X - (origin.X + width - 1);
                var dy = cell.Y < origin.Y ? origin.Y - cell.Y : cell.Y - (origin.Y + height - 1);
                var outside = dx > 0 || dy > 0;
                return outside && dx <= 1 && dy <= 1 && isOpen(cell);
            };
        }

        // start の次のマスから、いちばん近い goal のマスまで。start が goal なら空、行けなければ null。
        // 盤 (gridWidth x gridHeight) の外と、isOpen が false のマスには入らない。
        public static List<Cell> Find(int gridWidth, int gridHeight, Cell start, Func<Cell, bool> isOpen, Func<Cell, bool> isGoal)
        {
            if (gridWidth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(gridWidth), gridWidth, "gridWidth must be positive");
            }

            if (gridHeight <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(gridHeight), gridHeight, "gridHeight must be positive");
            }

            if (isOpen == null)
            {
                throw new ArgumentNullException(nameof(isOpen));
            }

            if (isGoal == null)
            {
                throw new ArgumentNullException(nameof(isGoal));
            }

            if (isGoal(start))
            {
                return new List<Cell>();
            }

            if (!Inside(gridWidth, gridHeight, start))
            {
                return null;
            }

            bool Open(Cell cell) => Inside(gridWidth, gridHeight, cell) && isOpen(cell);

            var cameFrom = new int[gridWidth * gridHeight];
            for (var i = 0; i < cameFrom.Length; i++)
            {
                cameFrom[i] = -1;
            }

            var startIndex = Index(gridWidth, start);
            cameFrom[startIndex] = startIndex;
            var queue = new Queue<Cell>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (var d = 0; d < _dx.Length; d++)
                {
                    var next = new Cell(cell.X + _dx[d], cell.Y + _dy[d]);
                    if (!Open(next) || cameFrom[Index(gridWidth, next)] >= 0)
                    {
                        continue;
                    }

                    if (_dx[d] != 0 && _dy[d] != 0
                        && (!Open(new Cell(cell.X + _dx[d], cell.Y)) || !Open(new Cell(cell.X, cell.Y + _dy[d]))))
                    {
                        continue;
                    }

                    cameFrom[Index(gridWidth, next)] = Index(gridWidth, cell);
                    if (isGoal(next))
                    {
                        return Trace(gridWidth, cameFrom, startIndex, next);
                    }

                    queue.Enqueue(next);
                }
            }

            return null;
        }

        private static bool Inside(int width, int height, Cell cell)
        {
            return cell.X >= 0 && cell.X < width && cell.Y >= 0 && cell.Y < height;
        }

        private static int Index(int width, Cell cell)
        {
            return (cell.Y * width) + cell.X;
        }

        private static List<Cell> Trace(int width, int[] cameFrom, int startIndex, Cell goal)
        {
            var path = new List<Cell>();
            var index = Index(width, goal);
            while (index != startIndex)
            {
                path.Add(new Cell(index % width, index / width));
                index = cameFrom[index];
            }

            path.Reverse();
            return path;
        }
    }
}

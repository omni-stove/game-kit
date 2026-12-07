using System;
using System.Collections.Generic;
using GameKit.World;

namespace GameKit.Navigation
{
    // 移動力で区切った、縦横 4 方向の移動範囲。マスごとに移動コストが違うので、歩数で広げる幅優先ではなくダイクストラで探す。
    // 通れるか・入るコスト・止まれるかはゲームの規則なので、呼び手が渡す。
    public static class CellReach
    {
        // 上・右・下・左の順に隣を見る。同じコストで着ける経路が 2 つあるとき、毎回同じ方を選ぶため。
        private static readonly int[] _dx = { 0, 1, 0, -1 };
        private static readonly int[] _dy = { -1, 0, 1, 0 };

        // canEnter が false のマスには入らない。canStop が false のマスは通れるが止まれない (出発のマスにはいつも止まれる)。
        // enterCost はそのマスへ入るコストで、負は断る。
        public static MoveRange Find(
            int width,
            int height,
            Cell origin,
            int budget,
            Func<Cell, bool> canEnter,
            Func<Cell, int> enterCost,
            Func<Cell, bool> canStop)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "width must be positive");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be positive");
            }

            if (budget < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(budget), budget, "budget must not be negative");
            }

            if (canEnter == null)
            {
                throw new ArgumentNullException(nameof(canEnter));
            }

            if (enterCost == null)
            {
                throw new ArgumentNullException(nameof(enterCost));
            }

            if (canStop == null)
            {
                throw new ArgumentNullException(nameof(canStop));
            }

            if (!Inside(width, height, origin))
            {
                throw new ArgumentOutOfRangeException(nameof(origin), origin, "the origin is outside the grid");
            }

            var steps = new Dictionary<Cell, PathStep> { { origin, new PathStep(0, origin) } };

            // 同じコストのマスは行ごとに左から取り出す。マスの番号を行優先にして、ヒープが番号の小さい方から返すようにする。
            var open = new MinHeap(true);
            var closed = new bool[width * height];
            open.Push(0f, Index(width, origin));
            while (open.TryPop(out _, out var index))
            {
                // 安いコストで入れ直したマスの古い項目は読み飛ばす。ヒープから項目を消せないため。
                if (closed[index])
                {
                    continue;
                }

                closed[index] = true;
                var current = new Cell(index % width, index / width);
                var currentCost = steps[current].Cost;

                for (var d = 0; d < _dx.Length; d++)
                {
                    var next = new Cell(current.X + _dx[d], current.Y + _dy[d]);
                    if (!Inside(width, height, next) || !canEnter(next))
                    {
                        continue;
                    }

                    var step = enterCost(next);
                    if (step < 0)
                    {
                        throw new InvalidOperationException("the cost to enter " + next + " is negative");
                    }

                    // currentCost + step と足してから比べないのは、大きな step で int が溢れて負になり、範囲に入ってしまうため。
                    if (step > budget - currentCost)
                    {
                        continue;
                    }

                    var cost = currentCost + step;

                    // 同じコストでは置き換えない。先に取り出したマスを 1 つ前のマスに残し、経路を決まったものにするため。
                    if (steps.TryGetValue(next, out var known) && cost >= known.Cost)
                    {
                        continue;
                    }

                    steps[next] = new PathStep(cost, current);
                    open.Push(cost, Index(width, next));
                }
            }

            var stops = new List<Cell>();
            foreach (var cell in steps.Keys)
            {
                if (cell == origin || canStop(cell))
                {
                    stops.Add(cell);
                }
            }

            stops.Sort(CompareCells);
            return new MoveRange(origin, steps, stops);
        }

        private static bool Inside(int width, int height, Cell cell)
        {
            return cell.X >= 0 && cell.X < width && cell.Y >= 0 && cell.Y < height;
        }

        private static int Index(int width, Cell cell)
        {
            return (cell.Y * width) + cell.X;
        }

        private static int CompareCells(Cell a, Cell b)
        {
            var byRow = a.Y.CompareTo(b.Y);
            return byRow != 0 ? byRow : a.X.CompareTo(b.X);
        }
    }
}

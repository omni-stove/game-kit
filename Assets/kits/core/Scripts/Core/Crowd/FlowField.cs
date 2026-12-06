using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class FlowField
    {
        private const byte _noDirection = byte.MaxValue;

        private static readonly int[] _stepColumn = { 1, 1, 0, -1, -1, -1, 0, 1 };
        private static readonly int[] _stepRow = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly float _diagonal = (float)Math.Sqrt(2.0);
        private static readonly float _inverseDiagonal = 1f / _diagonal;

        private readonly float[] _distance;
        private readonly byte[] _direction;
        private readonly CrowdHeap _heap;
        private int _builtVersion;

        public FlowField(CrowdGrid grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _distance = new float[grid.Spec.CellCount];
            _direction = new byte[grid.Spec.CellCount];
            _heap = new CrowdHeap(grid.Spec.CellCount);
            GoalColumn = -1;
            GoalRow = -1;
        }

        public CrowdGrid Grid { get; }

        public bool HasGoal => GoalColumn >= 0;

        public int GoalColumn { get; private set; }

        public int GoalRow { get; private set; }

        public bool IsStale => !HasGoal || _builtVersion != Grid.PathVersion;

        public int ReachableCount { get; private set; }

        public void Build(int goalColumn, int goalRow)
        {
            var goal = Grid.IndexOf(goalColumn, goalRow);
            GoalColumn = goalColumn;
            GoalRow = goalRow;
            _builtVersion = Grid.PathVersion;
            for (var i = 0; i < _distance.Length; i++)
            {
                _distance[i] = float.PositiveInfinity;
                _direction[i] = _noDirection;
            }

            ReachableCount = 0;
            if (!Grid.IsPassableAt(goal))
            {
                return;
            }

            Integrate(goal);
            PointBlockedCellsOut();
        }

        // 格子が変わっていなければ作り直さないので、毎フレーム呼んでよい。
        public bool Refresh()
        {
            if (!HasGoal || !IsStale)
            {
                return false;
            }

            Build(GoalColumn, GoalRow);
            return true;
        }

        public bool IsReachable(int column, int row)
        {
            return !float.IsPositiveInfinity(_distance[Grid.IndexOf(column, row)]);
        }

        public float DistanceAt(int column, int row)
        {
            return _distance[Grid.IndexOf(column, row)];
        }

        // 向きは X を世界の X、Y を世界の Z に置いた長さ 1 の向きで返す。目的地と、たどり着けないマスでは 0 を返す。
        public Vector2 DirectionAt(int column, int row)
        {
            var step = _direction[Grid.IndexOf(column, row)];
            if (step == _noDirection)
            {
                return Vector2.Zero;
            }

            var scale = (step & 1) == 1 ? _inverseDiagonal : 1f;
            return new Vector2(_stepColumn[step] * scale, _stepRow[step] * scale);
        }

        public Vector2 DirectionAt(Vector3 position)
        {
            return Grid.TryCellOf(position, out var column, out var row) ? DirectionAt(column, row) : Vector2.Zero;
        }

        public bool TryNextCell(int column, int row, out int nextColumn, out int nextRow)
        {
            var step = _direction[Grid.IndexOf(column, row)];
            if (step == _noDirection)
            {
                nextColumn = column;
                nextRow = row;
                return false;
            }

            nextColumn = column + _stepColumn[step];
            nextRow = row + _stepRow[step];
            return true;
        }

        private void Integrate(int goal)
        {
            var columns = Grid.Columns;
            _distance[goal] = 0f;
            _heap.Clear();
            _heap.Push(goal, 0f);
            while (_heap.Count > 0)
            {
                var cell = _heap.Pop(out var distance);
                if (distance > _distance[cell])
                {
                    continue;
                }

                ReachableCount++;
                var column = cell % columns;
                var row = cell / columns;
                for (var step = 0; step < 8; step++)
                {
                    var nextColumn = column + _stepColumn[step];
                    var nextRow = row + _stepRow[step];
                    if (!CanStep(column, row, step))
                    {
                        continue;
                    }

                    var next = nextRow * columns + nextColumn;
                    var length = (step & 1) == 1 ? _diagonal : 1f;
                    var candidate = distance + length * 0.5f * (Grid.CostAt(cell) + Grid.CostAt(next));
                    if (candidate < _distance[next])
                    {
                        _distance[next] = candidate;
                        _direction[next] = (byte)((step + 4) & 7);
                        _heap.Push(next, candidate);
                    }
                }
            }
        }

        // 押し合いや格子の書き換えで通れないマスに入ったユニットも止まらないよう、隣のたどり着けるマスへ向ける。
        private void PointBlockedCellsOut()
        {
            var columns = Grid.Columns;
            for (var cell = 0; cell < _distance.Length; cell++)
            {
                if (Grid.IsPassableAt(cell))
                {
                    continue;
                }

                var column = cell % columns;
                var row = cell / columns;
                var best = float.PositiveInfinity;
                for (var step = 0; step < 8; step++)
                {
                    var nextColumn = column + _stepColumn[step];
                    var nextRow = row + _stepRow[step];
                    if (!Grid.Contains(nextColumn, nextRow))
                    {
                        continue;
                    }

                    var next = nextRow * columns + nextColumn;
                    var through = _distance[next] + ((step & 1) == 1 ? _diagonal : 1f);
                    if (Grid.IsPassableAt(next) && through < best)
                    {
                        best = through;
                        _direction[cell] = (byte)step;
                    }
                }
            }
        }

        // 斜めに進むときは両脇のマスも通れることを求め、壁の角をすり抜けないようにする。
        private bool CanStep(int column, int row, int step)
        {
            var nextColumn = column + _stepColumn[step];
            var nextRow = row + _stepRow[step];
            if (!Grid.Contains(nextColumn, nextRow) || !Grid.IsPassableAt(nextRow * Grid.Columns + nextColumn))
            {
                return false;
            }

            if ((step & 1) == 0)
            {
                return true;
            }

            return Grid.IsPassableAt(row * Grid.Columns + nextColumn) && Grid.IsPassableAt(nextRow * Grid.Columns + column);
        }
    }
}

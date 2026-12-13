using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class FlowFieldCache
    {
        private readonly List<FlowField> _fields;
        private readonly long[] _lastUsed;

        // 上限で後に回した目的地のマスの番号を、求められた順に持つ。同じ目的地を二度並べないよう、並んでいるマスを別に覚える。
        private readonly Queue<int> _pending = new Queue<int>();
        // 並んでいるマスごとに、最後に求められた更新の番号を持つ。
        private readonly Dictionary<int, long> _queued = new Dictionary<int, long>();
        private long _clock;
        private long _update;

        public FlowFieldCache(CrowdGrid grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _fields = new List<FlowField>(grid.Spec.MaxFlowFields);
            _lastUsed = new long[grid.Spec.MaxFlowFields];
        }

        public CrowdGrid Grid { get; }

        public int Count => _fields.Count;

        public int Capacity => _lastUsed.Length;

        public int BuildCount { get; private set; }

        // 1 回の更新で作れる流れ場の数。0 なら上限なし。
        public int BuildsPerUpdate => Grid.Spec.MaxFlowFieldBuildsPerUpdate;

        // いまの更新で作った流れ場の数。For で作ったものも数える。
        public int BuildsThisUpdate { get; private set; }

        // 上限で後に回し、まだ作れていない目的地の数。
        public int PendingCount => _pending.Count;

        // 上限を超えたら最も長く使われていない目的地を手放す。手放した流れ場は書き換えず、持ち続けている側の向きを途中で変えない。
        // 1 回の更新の上限を見ずに必ず作る。上限に従わせるときは TryRequest を使う。
        public FlowField For(int goalColumn, int goalRow)
        {
            RequireGoal(goalColumn, goalRow);
            _clock++;
            var index = IndexOf(goalColumn, goalRow);
            if (index >= 0)
            {
                var field = _fields[index];
                _lastUsed[index] = _clock;
                if (field.Refresh())
                {
                    CountBuild();
                }

                return field;
            }

            return Build(goalColumn, goalRow);
        }

        public bool TryFor(Vector3 goal, out FlowField field)
        {
            if (!Grid.TryCellOf(goal, out var column, out var row))
            {
                field = null;
                return false;
            }

            field = For(column, row);
            return true;
        }

        // 1 回の更新の上限の内で流れ場を求める。今の格子で作った流れ場があれば true を返す。
        // 上限に達していれば作らずに目的地を後に回して false を返し、field には同じ目的地の前の流れ場を、無ければ null を渡す。
        // 後に回した目的地は BeginUpdate が求められた順に作るので、並んだ数を上限で割った回数の更新のうちに必ずできる。
        public bool TryRequest(int goalColumn, int goalRow, out FlowField field)
        {
            RequireGoal(goalColumn, goalRow);
            _clock++;
            var index = IndexOf(goalColumn, goalRow);
            if (index >= 0)
            {
                field = _fields[index];
                _lastUsed[index] = _clock;
                if (!field.IsStale)
                {
                    return true;
                }

                if (HasBudget())
                {
                    field.Refresh();
                    CountBuild();
                    return true;
                }

                Defer(goalColumn, goalRow);
                return false;
            }

            if (HasBudget())
            {
                field = Build(goalColumn, goalRow);
                return true;
            }

            Defer(goalColumn, goalRow);
            field = null;
            return false;
        }

        // 1 回の更新の始めに呼ぶ。数え直した上限の内で、前の更新で後に回した目的地を先頭から作る。
        // 格子を書き換えるなら、書き換えた後に呼ぶ。前に呼ぶと、ここで作った流れ場がすぐに古くなるため。
        // 直前の更新でも求められた目的地だけを作る。それより前に並んだきり求められていないものは、作らずに捨てる。
        public void BeginUpdate()
        {
            BuildsThisUpdate = 0;
            _update++;
            while (_pending.Count > 0 && HasBudget())
            {
                var cell = _pending.Dequeue();
                var askedAt = _queued[cell];
                _queued.Remove(cell);
                if (askedAt < _update - 1)
                {
                    continue;
                }

                var column = cell % Grid.Columns;
                var row = cell / Grid.Columns;
                _clock++;
                var index = IndexOf(column, row);
                if (index < 0)
                {
                    Build(column, row);
                    continue;
                }

                _lastUsed[index] = _clock;
                if (_fields[index].Refresh())
                {
                    CountBuild();
                }
            }
        }

        public void Clear()
        {
            _fields.Clear();
            _pending.Clear();
            _queued.Clear();
        }

        private FlowField Build(int goalColumn, int goalRow)
        {
            var built = new FlowField(Grid);
            built.Build(goalColumn, goalRow);
            CountBuild();
            if (_fields.Count < Capacity)
            {
                _fields.Add(built);
                _lastUsed[_fields.Count - 1] = _clock;
                return built;
            }

            var oldest = 0;
            for (var i = 1; i < _fields.Count; i++)
            {
                if (_lastUsed[i] < _lastUsed[oldest])
                {
                    oldest = i;
                }
            }

            _fields[oldest] = built;
            _lastUsed[oldest] = _clock;
            return built;
        }

        private int IndexOf(int goalColumn, int goalRow)
        {
            for (var i = 0; i < _fields.Count; i++)
            {
                var field = _fields[i];
                if (field.GoalColumn == goalColumn && field.GoalRow == goalRow)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool HasBudget()
        {
            return BuildsPerUpdate == 0 || BuildsThisUpdate < BuildsPerUpdate;
        }

        private void CountBuild()
        {
            BuildCount++;
            BuildsThisUpdate++;
        }

        private void Defer(int goalColumn, int goalRow)
        {
            var cell = Grid.IndexOf(goalColumn, goalRow);
            if (!_queued.ContainsKey(cell))
            {
                _pending.Enqueue(cell);
            }

            _queued[cell] = _update;
        }

        private void RequireGoal(int goalColumn, int goalRow)
        {
            if (!Grid.Contains(goalColumn, goalRow))
            {
                throw new ArgumentOutOfRangeException(nameof(goalColumn), goalColumn, "the goal must be within the grid");
            }
        }
    }
}

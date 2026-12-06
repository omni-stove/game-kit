using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class FlowFieldCache
    {
        private readonly List<FlowField> _fields;
        private readonly long[] _lastUsed;
        private long _clock;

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

        // 上限を超えたら最も長く使われていない目的地を手放す。手放した流れ場は書き換えず、持ち続けている側の向きを途中で変えない。
        public FlowField For(int goalColumn, int goalRow)
        {
            if (!Grid.Contains(goalColumn, goalRow))
            {
                throw new ArgumentOutOfRangeException(nameof(goalColumn), goalColumn, "the goal must be within the grid");
            }

            _clock++;
            for (var i = 0; i < _fields.Count; i++)
            {
                var field = _fields[i];
                if (field.GoalColumn == goalColumn && field.GoalRow == goalRow)
                {
                    _lastUsed[i] = _clock;
                    if (field.Refresh())
                    {
                        BuildCount++;
                    }

                    return field;
                }
            }

            var built = new FlowField(Grid);
            built.Build(goalColumn, goalRow);
            BuildCount++;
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

        public void Clear()
        {
            _fields.Clear();
        }
    }
}

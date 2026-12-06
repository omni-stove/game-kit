using System;

namespace GameKit.Core
{
    // GameKit.Navigation の MinHeap は別のアセンブリにあり、GameKit.Core からは参照できないので、流れ場の作り直しに要る分だけここに持つ。
    internal sealed class CrowdHeap
    {
        private int[] _cells;
        private float[] _keys;

        public CrowdHeap(int capacity)
        {
            _cells = new int[Math.Max(capacity, 1)];
            _keys = new float[_cells.Length];
        }

        public int Count { get; private set; }

        public void Clear()
        {
            Count = 0;
        }

        public void Push(int cell, float key)
        {
            if (Count == _cells.Length)
            {
                Array.Resize(ref _cells, _cells.Length * 2);
                Array.Resize(ref _keys, _keys.Length * 2);
            }

            var i = Count++;
            while (i > 0)
            {
                var parent = (i - 1) / 2;
                if (_keys[parent] <= key)
                {
                    break;
                }

                _cells[i] = _cells[parent];
                _keys[i] = _keys[parent];
                i = parent;
            }

            _cells[i] = cell;
            _keys[i] = key;
        }

        public int Pop(out float key)
        {
            var cell = _cells[0];
            key = _keys[0];
            Count--;
            if (Count == 0)
            {
                return cell;
            }

            var lastCell = _cells[Count];
            var lastKey = _keys[Count];
            var i = 0;
            while (true)
            {
                var child = i * 2 + 1;
                if (child >= Count)
                {
                    break;
                }

                if (child + 1 < Count && _keys[child + 1] < _keys[child])
                {
                    child++;
                }

                if (lastKey <= _keys[child])
                {
                    break;
                }

                _cells[i] = _cells[child];
                _keys[i] = _keys[child];
                i = child;
            }

            _cells[i] = lastCell;
            _keys[i] = lastKey;
            return cell;
        }
    }
}

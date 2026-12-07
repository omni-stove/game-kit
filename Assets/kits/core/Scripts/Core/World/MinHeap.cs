using System;
using System.Collections.Generic;

namespace GameKit.World
{
    // 経路探索 (GameKit.Navigation) と流れ場 (GameKit.Core) の両方が使うので、どちらも参照する GameKit.World に置く。
    public sealed class MinHeap
    {
        private readonly List<(float Key, int Value)> _items;
        private readonly bool _tieByValue;

        public MinHeap()
            : this(false)
        {
        }

        // 格子の探索は同じキーのマスを小さい番号から取り出させ、同じ費用の経路が 2 つあるときに毎回同じ方を選ぶ。
        // メッシュの探索と流れ場は値で並べない。並べ方を変えると、これまでの経路や流れの向きが変わるため。
        public MinHeap(bool tieByValue)
            : this(tieByValue, 0)
        {
        }

        public MinHeap(bool tieByValue, int capacity)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must not be negative");
            }

            _tieByValue = tieByValue;
            _items = new List<(float Key, int Value)>(capacity);
        }

        public bool TieByValue => _tieByValue;

        public int Count => _items.Count;

        public void Clear()
        {
            _items.Clear();
        }

        public void Push(float key, int value)
        {
            var item = (key, value);
            _items.Add(item);
            var i = _items.Count - 1;
            while (i > 0)
            {
                var parent = (i - 1) / 2;
                if (NotAfter(_items[parent], item))
                {
                    break;
                }

                _items[i] = _items[parent];
                i = parent;
            }

            _items[i] = item;
        }

        public bool TryPop(out float key, out int value)
        {
            if (_items.Count == 0)
            {
                key = 0f;
                value = -1;
                return false;
            }

            (key, value) = _items[0];
            var lastIndex = _items.Count - 1;
            var last = _items[lastIndex];
            _items.RemoveAt(lastIndex);
            if (lastIndex == 0)
            {
                return true;
            }

            var i = 0;
            while (true)
            {
                var child = i * 2 + 1;
                if (child >= lastIndex)
                {
                    break;
                }

                if (child + 1 < lastIndex && Less(_items[child + 1], _items[child]))
                {
                    child++;
                }

                if (NotAfter(last, _items[child]))
                {
                    break;
                }

                _items[i] = _items[child];
                i = child;
            }

            _items[i] = last;
            return true;
        }

        private bool Less((float Key, int Value) a, (float Key, int Value) b)
        {
            return _tieByValue && a.Key == b.Key ? a.Value < b.Value : a.Key < b.Key;
        }

        // Less の否定にしないのは、キーが NaN のときにこれまでと同じ位置へ置くため。
        private bool NotAfter((float Key, int Value) a, (float Key, int Value) b)
        {
            return _tieByValue && a.Key == b.Key ? a.Value <= b.Value : a.Key <= b.Key;
        }
    }
}

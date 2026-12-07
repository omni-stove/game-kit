using System;

namespace GameKit.Core
{
    // tick ごとの記録を古い順に決まった数だけ持つ。値の中身 (どれを補間し、どれを前の記録のまま持つか、向きを Lerp か Slerp か) は
    // 使う側ごとに違うので、間の値は渡された関数で作る。
    public sealed class TickHistory<T>
    {
        private readonly int[] _ticks;
        private readonly T[] _values;
        private readonly Func<T, T, float, T> _blend;
        private int _start;

        // blend は (前の記録, 後の記録, 0〜1 の割合) から間の値を作る。null なら間は前の記録のまま持つ。
        public TickHistory(int capacity, SameTickRule sameTick = SameTickRule.Overwrite, Func<T, T, float, T> blend = null)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be positive");
            }

            if (sameTick != SameTickRule.Overwrite && sameTick != SameTickRule.Drop)
            {
                throw new ArgumentOutOfRangeException(nameof(sameTick), sameTick, "unknown same tick rule");
            }

            _ticks = new int[capacity];
            _values = new T[capacity];
            SameTick = sameTick;
            _blend = blend;
        }

        public int Capacity => _ticks.Length;

        public int Count { get; private set; }

        public SameTickRule SameTick { get; }

        // 残したら true。SameTickRule.Drop で同じか古い tick を捨てたら false。
        public bool Record(int tick, T value)
        {
            if (Count > 0)
            {
                var newest = IndexOf(Count - 1);
                if (tick <= _ticks[newest])
                {
                    if (SameTick == SameTickRule.Drop)
                    {
                        return false;
                    }

                    if (tick < _ticks[newest])
                    {
                        throw new ArgumentOutOfRangeException(nameof(tick), tick, "tick must not be older than the newest record");
                    }

                    _values[newest] = value;
                    return true;
                }
            }

            int index;
            if (Count < Capacity)
            {
                index = IndexOf(Count);
                Count++;
            }
            else
            {
                index = _start;
                _start = (_start + 1) % Capacity;
            }

            _ticks[index] = tick;
            _values[index] = value;
            return true;
        }

        public void Clear()
        {
            // 隠れている間など毎フレーム呼ばれることがあり、空のときは記録を減らすたびに消してあるので消し直さない
            if (Count == 0)
            {
                return;
            }

            _start = 0;
            Count = 0;

            // 値が参照を持つ型のとき、消した記録が古い物を掴み続けないようにする
            Array.Clear(_values, 0, _values.Length);
        }

        public bool TryGetRange(out int oldestTick, out int newestTick)
        {
            if (Count == 0)
            {
                oldestTick = 0;
                newestTick = 0;
                return false;
            }

            oldestTick = _ticks[IndexOf(0)];
            newestTick = _ticks[IndexOf(Count - 1)];
            return true;
        }

        // index は古い方から 0 で数える。
        public int TickAt(int index)
        {
            return _ticks[Checked(index)];
        }

        public T ValueAt(int index)
        {
            return _values[Checked(index)];
        }

        public void ReplaceAt(int index, T value)
        {
            _values[Checked(index)] = value;
        }

        // tick ちょうどの記録の位置。無ければ index は -1。
        public bool TryFind(int tick, out int index)
        {
            index = -1;
            if (Count == 0 || tick < _ticks[IndexOf(0)] || tick > _ticks[IndexOf(Count - 1)])
            {
                return false;
            }

            var lo = 0;
            var hi = Count - 1;
            while (lo <= hi)
            {
                var mid = (lo + hi) / 2;
                var midTick = _ticks[IndexOf(mid)];
                if (midTick == tick)
                {
                    index = mid;
                    return true;
                }

                if (midTick < tick)
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return false;
        }

        public void DropOldest(int count)
        {
            if (count < 0 || count > Count)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "count must be between 0 and Count");
            }

            for (var i = 0; i < count; i++)
            {
                _values[IndexOf(i)] = default;
            }

            _start = IndexOf(count);
            Count -= count;
        }

        // 最も古い記録より前・最も新しい記録より後は false。
        public bool TrySample(double tick, out T value)
        {
            return Sample(tick, false, out value);
        }

        // 最も古い記録より前は最も古い記録、最も新しい記録より後は最も新しい記録にする。
        public bool TrySampleClamped(double tick, out T value)
        {
            return Sample(tick, true, out value);
        }

        private bool Sample(double tick, bool clamp, out T value)
        {
            value = default;
            if (Count == 0 || double.IsNaN(tick))
            {
                return false;
            }

            var oldest = IndexOf(0);
            if (tick <= _ticks[oldest])
            {
                if (tick < _ticks[oldest] && !clamp)
                {
                    return false;
                }

                value = _values[oldest];
                return true;
            }

            var newest = IndexOf(Count - 1);
            if (tick >= _ticks[newest])
            {
                if (tick > _ticks[newest] && !clamp)
                {
                    return false;
                }

                value = _values[newest];
                return true;
            }

            // 直前で両端の間にあると確かめてあり、tick 以下の記録は必ず見つかって最も新しい記録でもないので、その場合は扱わない。
            var lo = 0;
            var hi = Count - 1;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (_ticks[IndexOf(mid)] <= tick)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            var before = IndexOf(lo);
            if (_ticks[before] == tick || _blend == null)
            {
                value = _values[before];
                return true;
            }

            var after = IndexOf(lo + 1);
            var t = (float)((tick - _ticks[before]) / ((double)_ticks[after] - _ticks[before]));
            value = _blend(_values[before], _values[after], t);
            return true;
        }

        private int Checked(int index)
        {
            if (index < 0 || index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be between 0 and Count - 1");
            }

            return IndexOf(index);
        }

        private int IndexOf(int logical)
        {
            return (_start + logical) % Capacity;
        }
    }
}

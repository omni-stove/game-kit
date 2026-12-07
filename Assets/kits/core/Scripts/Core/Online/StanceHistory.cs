using System;

namespace GameKit.Core
{
    // 生成の入口を総称でない型に置くのは、総称型の static メンバーは呼ぶ側が型引数を毎回書くことになるため。
    public static class StanceHistory
    {
        public static LagCompensator<TStance> NewCompensator<TStance>(
            int historyCapacity = HitboxHistory.DefaultCapacity,
            int maxRewindTicks = LagCompensator<TStance>.DefaultMaxRewindTicks)
        {
            return new LagCompensator<TStance>(capacity => new StanceHistory<TStance>(capacity), historyCapacity, maxRewindTicks);
        }
    }

    // 位置 (HitboxHistory) と違って補間しない。姿勢はある tick で切り替わるもので、
    // 途中の姿勢 (半分しゃがんだカプセルなど) はサーバーにもクライアントにも存在しないため。
    public sealed class StanceHistory<TStance> : IStanceHistory<TStance>
    {
        private readonly int[] _ticks;
        private readonly TStance[] _stances;
        private int _start;

        public int Capacity => _ticks.Length;

        public int Count { get; private set; }

        public StanceHistory(int capacity = HitboxHistory.DefaultCapacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be positive");
            }

            _ticks = new int[capacity];
            _stances = new TStance[capacity];
        }

        public void Record(int tick, TStance stance)
        {
            if (Count > 0)
            {
                var newest = IndexOf(Count - 1);
                if (tick < _ticks[newest])
                {
                    throw new ArgumentOutOfRangeException(nameof(tick), tick, "tick must not be older than the newest record");
                }

                if (tick == _ticks[newest])
                {
                    _stances[newest] = stance;
                    return;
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
            _stances[index] = stance;
        }

        public bool TrySample(double tick, out TStance stance)
        {
            stance = default;
            if (Count == 0 || double.IsNaN(tick))
            {
                return false;
            }

            if (tick < _ticks[IndexOf(0)] || tick > _ticks[IndexOf(Count - 1)])
            {
                return false;
            }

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

            stance = _stances[IndexOf(lo)];
            return true;
        }

        private int IndexOf(int logical)
        {
            return (_start + logical) % Capacity;
        }
    }
}

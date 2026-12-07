using System;
using GameKit.Core;

namespace GameKit.Net
{
    // 姿勢の中身 (どの値を補間し、どれを前の記録のまま持つか) はゲームごとに違うので、間の姿勢は呼ぶ側の関数で作る。
    public sealed class RemoteTrack<TPose>
    {
        // 60Hz で 1 秒分。表示は数 tick 遅れなので足りる。
        public const int DefaultCapacity = 64;

        private readonly TickHistory<TPose> _history;

        public RemoteTrack(Func<TPose, TPose, float, TPose> lerp, int capacity = DefaultCapacity)
        {
            if (capacity < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 2");
            }

            if (lerp == null)
            {
                throw new ArgumentNullException(nameof(lerp));
            }

            // 記録より古い tick・同じ tick は順が入れ替わって届いたものなので捨てる。
            _history = new TickHistory<TPose>(capacity, SameTickRule.Drop, lerp);
        }

        public int Capacity => _history.Capacity;

        public int Count => _history.Count;

        public int NewestTick => _history.TryGetRange(out _, out var newest) ? newest : -1;

        public void Record(int tick, TPose pose)
        {
            _history.Record(tick, pose);
        }

        public void Clear()
        {
            _history.Clear();
        }

        // 記録の範囲の外は、知っている一番近い姿勢にする。
        public bool TrySample(double tick, out TPose pose)
        {
            return _history.TrySampleClamped(tick, out pose);
        }
    }
}

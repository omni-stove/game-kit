using System;

namespace GameKit.Net
{
    // 受け手ごとに 1 つ持つ。毎 tick 送るので、GC を起こさないよう、入れ物は tick の剰余の位置に作り置いて使い回す。
    public sealed class SentSnapshotHistory<TSnapshot>
        where TSnapshot : DeltaSnapshot<TSnapshot>, new()
    {
        public const int DefaultLength = 32;

        private readonly TSnapshot[] _sent;
        private int _acked = SnapshotHistory<TSnapshot>.NoTick;

        public SentSnapshotHistory(int length = DefaultLength)
        {
            if (length < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, "length must be at least 1");
            }

            _sent = new TSnapshot[length];
        }

        public int Length => _sent.Length;

        public int AckedTick => _acked;

        public TSnapshot Next(int tick)
        {
            if (tick < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tick), tick, "tick must not be negative");
            }

            var slot = tick % Length;
            var snapshot = _sent[slot] ??= new TSnapshot();
            snapshot.Clear();
            return snapshot;
        }

        // 届いた順が入れ替わっても基準を古い方へ戻さない。送っていない tick を言われたら基準にしない
        public void Acknowledge(int tick)
        {
            if (tick > _acked && tick >= 0 && _sent[tick % Length]?.Tick == tick)
            {
                _acked = tick;
            }
        }

        public TSnapshot Baseline(int tick)
        {
            if (_acked == SnapshotHistory<TSnapshot>.NoTick || _acked >= tick || tick - _acked >= Length)
            {
                return null;
            }

            var baseline = _sent[_acked % Length];
            return baseline != null && baseline.Tick == _acked ? baseline : null;
        }
    }
}

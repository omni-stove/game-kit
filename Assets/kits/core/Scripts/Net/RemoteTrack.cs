using System;

namespace GameKit.Net
{
    // 姿勢の中身 (どの値を補間し、どれを前の記録のまま持つか) はゲームごとに違うので、間の姿勢は呼ぶ側の関数で作る。
    public sealed class RemoteTrack<TPose>
    {
        // 60Hz で 1 秒分。表示は数 tick 遅れなので足りる。
        public const int DefaultCapacity = 64;

        private readonly int[] _ticks;
        private readonly TPose[] _poses;
        private readonly Func<TPose, TPose, float, TPose> _lerp;
        private int _start;
        private int _count;

        public RemoteTrack(Func<TPose, TPose, float, TPose> lerp, int capacity = DefaultCapacity)
        {
            if (capacity < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 2");
            }

            _lerp = lerp ?? throw new ArgumentNullException(nameof(lerp));
            _ticks = new int[capacity];
            _poses = new TPose[capacity];
        }

        public int Capacity => _ticks.Length;

        public int Count => _count;

        public int NewestTick => _count > 0 ? _ticks[IndexOf(_count - 1)] : -1;

        // 記録より古い tick・同じ tick は順が入れ替わって届いたものなので捨てる。
        public void Record(int tick, TPose pose)
        {
            if (_count > 0 && tick <= NewestTick)
            {
                return;
            }

            if (_count == _ticks.Length)
            {
                _start = (_start + 1) % _ticks.Length;
                _count--;
            }

            var index = IndexOf(_count);
            _ticks[index] = tick;
            _poses[index] = pose;
            _count++;
        }

        public void Clear()
        {
            // 隠れている間は毎回呼ばれるので、空なら (記録は Clear でしか減らず、空のときはもう消してある) 消し直さない
            if (_count == 0)
            {
                return;
            }

            _start = 0;
            _count = 0;

            // 姿勢が参照を持つ型のとき、消した記録が古い物を掴み続けないようにする
            Array.Clear(_poses, 0, _poses.Length);
        }

        public bool TrySample(double tick, out TPose pose)
        {
            pose = default;
            if (_count == 0)
            {
                return false;
            }

            if (tick <= _ticks[IndexOf(0)])
            {
                pose = _poses[IndexOf(0)];
                return true;
            }

            for (var i = _count - 1; i >= 0; i--)
            {
                var index = IndexOf(i);
                if (_ticks[index] > tick)
                {
                    continue;
                }

                if (i == _count - 1)
                {
                    pose = _poses[index];
                    return true;
                }

                var nextIndex = IndexOf(i + 1);
                var t = (float)((tick - _ticks[index]) / ((double)_ticks[nextIndex] - _ticks[index]));
                pose = _lerp(_poses[index], _poses[nextIndex], t);
                return true;
            }

            pose = _poses[IndexOf(0)];
            return true;
        }

        private int IndexOf(int logical)
        {
            return (_start + logical) % _ticks.Length;
        }
    }
}

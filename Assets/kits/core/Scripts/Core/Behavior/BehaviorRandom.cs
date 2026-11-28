using System;

namespace GameKit.Core
{
    // System.Random は種が同じでも実行環境 (Mono と .NET) で並びが同じとは決まっていないので、サーバーと手元で同じ結果になるよう自前で回す。
    public sealed class BehaviorRandom
    {
        private const long _modulus = 2147483647L;
        private const long _multiplier = 48271L;
        private const int _floatSteps = 1 << 24;

        private long _state;

        public BehaviorRandom(int seed)
        {
            Seed = seed;
            _state = ((uint)seed % (_modulus - 1L)) + 1L;
        }

        public int Seed { get; }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "maxExclusive must be positive");
            }

            _state = _state * _multiplier % _modulus;
            return (int)((_state - 1L) % maxExclusive);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "maxExclusive must be greater than minInclusive");
            }

            return (int)(minInclusive + (long)NextInt((int)Math.Min(int.MaxValue, (long)maxExclusive - minInclusive)));
        }

        // double を float に丸めると 1 に届くことがあるので、24 ビットの刻みで [0, 1) に収める。
        public float NextFloat()
        {
            return NextInt(_floatSteps) * (1f / _floatSteps);
        }
    }
}

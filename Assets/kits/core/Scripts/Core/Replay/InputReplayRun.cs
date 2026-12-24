using System;

namespace GameKit.Core
{
    // 同じ入力が続く刻みを 1 つにまとめる。止まっている間や押し続けている間の記録が、刻みの数に比例して大きくならないため。
    public readonly struct InputReplayRun
    {
        private readonly byte[] _input;

        public InputReplayRun(byte[] input, int count)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "a run covers at least one step");
            }

            _input = (byte[])input.Clone();
            Count = count;
        }

        public ReadOnlySpan<byte> Input => _input;

        public int Count { get; }
    }
}

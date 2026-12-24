using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // FrameClock が 1 刻みごとに呼ぶ処理の中で Record を呼ぶ。FrameClock の外で数えると、進まなかった刻みや捨てた刻みまで記録してしまうため。
    public sealed class InputReplayRecorder<TInput>
    {
        private readonly InputReplayHeader _start;
        private readonly InputReplayEncoder<TInput> _encode;
        private readonly List<InputReplayRun> _runs = new List<InputReplayRun>();
        private readonly List<InputReplayMark> _marks = new List<InputReplayMark>();
        private readonly byte[] _scratch;
        private byte[] _current;
        private int _currentCount;
        private InputReplay _finished;

        public InputReplayRecorder(InputReplayHeader start, int inputBytes, InputReplayEncoder<TInput> encode)
        {
            _start = start ?? throw new ArgumentNullException(nameof(start));
            if (inputBytes < 1 || inputBytes > InputReplayFile.MaxInputBytes)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(inputBytes), inputBytes, "inputBytes must be from 1 to " + ReplayFile.Text(InputReplayFile.MaxInputBytes));
            }

            _encode = encode ?? throw new ArgumentNullException(nameof(encode));
            InputBytes = inputBytes;
            _scratch = new byte[inputBytes];
        }

        public InputReplayHeader Start => _start;

        public int InputBytes { get; }

        public int StepCount { get; private set; }

        public int RunCount => _runs.Count + (_current == null ? 0 : 1);

        public bool IsFinished => _finished != null;

        public void Record(TInput input)
        {
            ThrowIfFinished();
            if (StepCount == int.MaxValue)
            {
                throw new InvalidOperationException("the replay already holds " + ReplayFile.Text(int.MaxValue) + " steps");
            }

            // 前の刻みの値が残ると、書かれなかったバイトで同じ入力が別の入力に見えるので毎回 0 に戻す。
            Array.Clear(_scratch, 0, _scratch.Length);
            _encode(input, _scratch);
            if (_current != null && new ReadOnlySpan<byte>(_scratch).SequenceEqual(_current))
            {
                _currentCount++;
            }
            else
            {
                CloseRun();
                _current = (byte[])_scratch.Clone();
                _currentCount = 1;
            }

            StepCount++;
        }

        // 次に記録する刻みの前に印を入れる。
        public void Mark(int id)
        {
            ThrowIfFinished();
            _marks.Add(new InputReplayMark(StepCount, id));
        }

        public InputReplay Finish(ulong finalStateHash)
        {
            ThrowIfFinished();
            CloseRun();
            _finished = new InputReplay(_start.WithEnd(StepCount, finalStateHash), InputBytes, _runs, _marks);
            return _finished;
        }

        private void CloseRun()
        {
            if (_current == null)
            {
                return;
            }

            _runs.Add(new InputReplayRun(_current, _currentCount));
            _current = null;
            _currentCount = 0;
        }

        private void ThrowIfFinished()
        {
            if (_finished != null)
            {
                throw new InvalidOperationException("the input replay is already finished");
            }
        }
    }
}

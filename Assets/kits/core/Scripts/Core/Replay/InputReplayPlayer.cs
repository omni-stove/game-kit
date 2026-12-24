using System;

namespace GameKit.Core
{
    // 刻みごとに、まず TryTakeMark で印を受けきってから TryNext で入力を受ける。
    public sealed class InputReplayPlayer<TInput>
    {
        private readonly InputReplayDecoder<TInput> _decode;
        private int _runIndex;
        private int _usedInRun;
        private int _markIndex;

        public InputReplayPlayer(InputReplay replay, InputReplayDecoder<TInput> decode)
        {
            Replay = replay ?? throw new ArgumentNullException(nameof(replay));
            _decode = decode ?? throw new ArgumentNullException(nameof(decode));
        }

        public InputReplay Replay { get; }

        // 次に返す刻みの番号。
        public int Step { get; private set; }

        public bool IsEnded => Step >= Replay.StepCount && _markIndex >= Replay.Marks.Count;

        public bool TryTakeMark(out int id)
        {
            var marks = Replay.Marks;
            if (_markIndex < marks.Count && marks[_markIndex].Step == Step)
            {
                id = marks[_markIndex].Id;
                _markIndex++;
                return true;
            }

            id = 0;
            return false;
        }

        // 受けなかった印は飛ばす。印を使わないキットでも入力だけで進められるようにするため。
        public bool TryNext(out TInput input)
        {
            var marks = Replay.Marks;
            if (Step >= Replay.StepCount)
            {
                // 最後の刻みより後ろの印も、受けなければ IsEnded が立たなくなるので飛ばす。
                _markIndex = marks.Count;
                input = default;
                return false;
            }

            while (_markIndex < marks.Count && marks[_markIndex].Step <= Step)
            {
                _markIndex++;
            }

            var run = Replay.Runs[_runIndex];
            input = _decode(run.Input);
            _usedInRun++;
            if (_usedInRun >= run.Count)
            {
                _runIndex++;
                _usedInRun = 0;
            }

            Step++;
            return true;
        }

        public void Reset()
        {
            Step = 0;
            _runIndex = 0;
            _usedInRun = 0;
            _markIndex = 0;
        }
    }
}

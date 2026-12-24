using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 固定の刻みで進む 1 人用のキットの入力だけの記録。ReplayFile (通信路のメッセージと接続の記録) とは形を混ぜない。
    public sealed class InputReplay
    {
        private readonly InputReplayRun[] _runs;
        private readonly InputReplayMark[] _marks;

        public InputReplay(InputReplayHeader header, int inputBytes, IReadOnlyList<InputReplayRun> runs, IReadOnlyList<InputReplayMark> marks)
        {
            Header = header ?? throw new ArgumentNullException(nameof(header));
            if (inputBytes < 1 || inputBytes > InputReplayFile.MaxInputBytes)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(inputBytes), inputBytes, "inputBytes must be from 1 to " + ReplayFile.Text(InputReplayFile.MaxInputBytes));
            }

            if (runs == null)
            {
                throw new ArgumentNullException(nameof(runs));
            }

            if (marks == null)
            {
                throw new ArgumentNullException(nameof(marks));
            }

            InputBytes = inputBytes;
            _runs = new InputReplayRun[runs.Count];
            long steps = 0;
            for (var i = 0; i < runs.Count; i++)
            {
                var run = runs[i];
                if (run.Input.Length != inputBytes)
                {
                    throw new ArgumentException(
                        "run " + ReplayFile.Text(i) + " holds " + ReplayFile.Text(run.Input.Length) + " bytes but every input is " + ReplayFile.Text(inputBytes),
                        nameof(runs));
                }

                steps += run.Count;
                _runs[i] = run;
            }

            if (steps != header.StepCount)
            {
                throw new ArgumentException(
                    "the runs cover " + ReplayFile.Text(steps) + " steps but the header says " + ReplayFile.Text(header.StepCount), nameof(runs));
            }

            _marks = new InputReplayMark[marks.Count];
            var lastStep = 0;
            for (var i = 0; i < marks.Count; i++)
            {
                var mark = marks[i];
                if (mark.Step < lastStep || mark.Step > header.StepCount)
                {
                    throw new ArgumentException(
                        "mark " + ReplayFile.Text(i) + " is at step " + ReplayFile.Text(mark.Step) + "; marks go in step order from "
                        + ReplayFile.Text(lastStep) + " to " + ReplayFile.Text(header.StepCount),
                        nameof(marks));
                }

                lastStep = mark.Step;
                _marks[i] = mark;
            }
        }

        public InputReplayHeader Header { get; }

        public int InputBytes { get; }

        public int StepCount => Header.StepCount;

        public IReadOnlyList<InputReplayRun> Runs => _runs;

        public IReadOnlyList<InputReplayMark> Marks => _marks;

        public InputReplayVerdict Check(string kitId, ulong contentHash, int stepsPerSecond)
        {
            return Header.Check(kitId, contentHash, stepsPerSecond);
        }

        // 一覧を前から辿るので、順に読むときは InputReplayPlayer を使う。
        public ReadOnlySpan<byte> InputAt(int step)
        {
            if (step < 0 || step >= StepCount)
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "step must be from 0 to " + ReplayFile.Text(StepCount - 1));
            }

            var start = 0;
            foreach (var run in _runs)
            {
                if (step < start + run.Count)
                {
                    return run.Input;
                }

                start += run.Count;
            }

            throw new InvalidOperationException("the runs end before step " + ReplayFile.Text(step));
        }
    }
}

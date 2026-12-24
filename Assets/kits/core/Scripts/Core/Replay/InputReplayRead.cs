using System;

namespace GameKit.Core
{
    public readonly struct InputReplayRead
    {
        private InputReplayRead(InputReplayReadStatus status, InputReplay replay, string problem)
        {
            Status = status;
            Replay = replay;
            Problem = problem ?? string.Empty;
        }

        public static InputReplayRead Missing => new InputReplayRead(InputReplayReadStatus.Missing, null, null);

        public InputReplayReadStatus Status { get; }

        // Found のときだけ持つ。違うキットや内容のものは再生させないので渡さない。
        public InputReplay Replay { get; }

        // Corrupt のときの読めなかった理由 (ログ用)。
        public string Problem { get; }

        public bool IsFound => Status == InputReplayReadStatus.Found;

        public static InputReplayRead Corrupt(string problem)
        {
            return new InputReplayRead(InputReplayReadStatus.Corrupt, null, problem);
        }

        public static InputReplayRead Checked(InputReplay replay, string kitId, ulong contentHash, int stepsPerSecond)
        {
            if (replay == null)
            {
                throw new ArgumentNullException(nameof(replay));
            }

            switch (replay.Check(kitId, contentHash, stepsPerSecond))
            {
                case InputReplayVerdict.OtherKit:
                    return new InputReplayRead(InputReplayReadStatus.OtherKit, null, null);
                case InputReplayVerdict.OtherContent:
                    return new InputReplayRead(InputReplayReadStatus.OtherContent, null, null);
                case InputReplayVerdict.OtherStepRate:
                    return new InputReplayRead(InputReplayReadStatus.OtherStepRate, null, null);
                default:
                    return new InputReplayRead(InputReplayReadStatus.Found, replay, null);
            }
        }
    }
}

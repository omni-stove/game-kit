using GameKit.Core;

namespace Shmup.Core
{
    public readonly struct ReplayResult
    {
        public ReplayResult(InputReplayVerdict verdict, int steps, ulong expectedStateHash, ulong finalStateHash, Outcome outcome)
        {
            Verdict = verdict;
            Steps = steps;
            ExpectedStateHash = expectedStateHash;
            FinalStateHash = finalStateHash;
            Outcome = outcome;
        }

        public InputReplayVerdict Verdict { get; }

        public int Steps { get; }

        public ulong ExpectedStateHash { get; }

        public ulong FinalStateHash { get; }

        public Outcome Outcome { get; }

        public bool IsPlayable => Verdict == InputReplayVerdict.Playable;

        public bool Matches => IsPlayable && ExpectedStateHash == FinalStateHash;
    }
}

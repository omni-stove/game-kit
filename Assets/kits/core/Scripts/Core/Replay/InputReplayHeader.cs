using System;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class InputReplayHeader
    {
        public InputReplayHeader(
            string kitId,
            ulong contentHash,
            int stepsPerSecond,
            ulong seed,
            DateTime recordedAtUtc,
            int stepCount = 0,
            ulong finalStateHash = 0)
        {
            if (string.IsNullOrEmpty(kitId))
            {
                throw new ArgumentException("kitId must not be empty", nameof(kitId));
            }

            if (kitId.Length > InputReplayFile.MaxTextLength)
            {
                throw new ArgumentException(
                    "kitId is " + ReplayFile.Text(kitId.Length) + " characters; at most " + ReplayFile.Text(InputReplayFile.MaxTextLength) + " fit in a replay",
                    nameof(kitId));
            }

            if (stepsPerSecond < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepsPerSecond), stepsPerSecond, "stepsPerSecond must be at least 1");
            }

            // 一覧は端末をまたいで並べるので、地域の時刻が混ざると順が狂う。
            if (recordedAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("recordedAtUtc must be a UTC time", nameof(recordedAtUtc));
            }

            if (stepCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stepCount), stepCount, "stepCount must not be negative");
            }

            KitId = kitId;
            ContentHash = contentHash;
            StepsPerSecond = stepsPerSecond;
            Seed = seed;
            RecordedAtUtc = recordedAtUtc;
            StepCount = stepCount;
            FinalStateHash = finalStateHash;
        }

        public int FormatVersion => InputReplayFile.FormatVersion;

        public string KitId { get; }

        // 読んだ JSON の中身から作る (StateHash)。調整の値が変わると同じ入力でも進行が変わるので、違うものは再生しない。
        public ulong ContentHash { get; }

        public int StepsPerSecond { get; }

        public ulong Seed { get; }

        public DateTime RecordedAtUtc { get; }

        public int StepCount { get; }

        public ulong FinalStateHash { get; }

        public float DurationSeconds => StepCount / (float)StepsPerSecond;

        public InputReplayHeader WithEnd(int stepCount, ulong finalStateHash)
        {
            return new InputReplayHeader(KitId, ContentHash, StepsPerSecond, Seed, RecordedAtUtc, stepCount, finalStateHash);
        }

        public InputReplayVerdict Check(string kitId, ulong contentHash, int stepsPerSecond)
        {
            if (!string.Equals(KitId, kitId, StringComparison.Ordinal))
            {
                return InputReplayVerdict.OtherKit;
            }

            if (ContentHash != contentHash)
            {
                return InputReplayVerdict.OtherContent;
            }

            if (StepsPerSecond != stepsPerSecond)
            {
                return InputReplayVerdict.OtherStepRate;
            }

            return InputReplayVerdict.Playable;
        }

        public override string ToString()
        {
            return "kit=" + KitId
                + " content=" + ContentHash.ToString("X16", CultureInfo.InvariantCulture)
                + " stepsPerSecond=" + ReplayFile.Text(StepsPerSecond)
                + " seed=" + Seed.ToString("X16", CultureInfo.InvariantCulture)
                + " recorded=" + RecordedAtUtc.ToString("o", CultureInfo.InvariantCulture)
                + " steps=" + ReplayFile.Text(StepCount)
                + " finalState=" + FinalStateHash.ToString("X16", CultureInfo.InvariantCulture);
        }
    }
}

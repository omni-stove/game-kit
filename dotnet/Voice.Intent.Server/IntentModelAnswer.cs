using System;

namespace Voice.Intent.Server
{
    internal enum IntentModelOutcome
    {
        Answered,
        TimedOut,
        Failed,
    }

    // 待ちきれない・失敗も答えの 1 つとして返し、中継の応答の番号を呼んだ側で決められるようにする。
    internal sealed class IntentModelAnswer
    {
        private IntentModelAnswer(IntentModelOutcome outcome, string json, string detail)
        {
            Outcome = outcome;
            Json = json;
            Detail = detail ?? string.Empty;
        }

        public IntentModelOutcome Outcome { get; }

        // Answered のときだけ持つ、VoiceLlmJson の応答の形の JSON。まだ確かめていない。
        public string Json { get; }

        // ログに書く、答えの量や失敗のわけ。
        public string Detail { get; }

        public static IntentModelAnswer Answered(string json, string detail)
        {
            return new IntentModelAnswer(IntentModelOutcome.Answered, json ?? throw new ArgumentNullException(nameof(json)), detail);
        }

        public static IntentModelAnswer TimedOut(string detail)
        {
            return new IntentModelAnswer(IntentModelOutcome.TimedOut, null, detail);
        }

        public static IntentModelAnswer Failed(string detail)
        {
            return new IntentModelAnswer(IntentModelOutcome.Failed, null, detail);
        }
    }
}

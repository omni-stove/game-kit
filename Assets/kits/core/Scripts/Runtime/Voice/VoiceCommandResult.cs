using GameKit.Core;

namespace GameKit.Runtime
{
    // 1 つの区切りを命令にするまでの各段の結果と時間。段を通らなかったときは、その結果は null で時間は 0。
    public sealed class VoiceCommandResult
    {
        internal VoiceCommandResult(
            VoiceCommandOutcome outcome,
            float audioSeconds,
            GameLanguage language,
            string text,
            string failure,
            VoiceMatch grammarMatch,
            VoiceMatch llmMatch,
            string llmFailure,
            double recognizeSeconds,
            double matchSeconds,
            double llmSeconds)
        {
            Outcome = outcome;
            AudioSeconds = audioSeconds;
            Language = language;
            Text = text ?? string.Empty;
            Failure = failure;
            GrammarMatch = grammarMatch;
            LlmMatch = llmMatch;
            LlmFailure = llmFailure;
            RecognizeSeconds = recognizeSeconds;
            MatchSeconds = matchSeconds;
            LlmSeconds = llmSeconds;
        }

        public VoiceCommandOutcome Outcome { get; }

        public bool IsAccepted => Outcome == VoiceCommandOutcome.Accepted;

        public float AudioSeconds { get; }

        // 認識した言語。認識に届かなかったときは設定の言語。
        public GameLanguage Language { get; }

        public string Text { get; }

        // 認識器が使えない・失敗したときの理由。
        public string Failure { get; }

        public VoiceMatch GrammarMatch { get; }

        public VoiceMatch LlmMatch { get; }

        // LLM の口が投げたときの理由。断った応答は LlmMatch に入る。
        public string LlmFailure { get; }

        // 最後に決めた結果。LLM に回したならその結果、回さなかったなら文法の結果。
        public VoiceMatch Match => LlmMatch ?? GrammarMatch;

        public double RecognizeSeconds { get; }

        public double MatchSeconds { get; }

        public double LlmSeconds { get; }
    }
}

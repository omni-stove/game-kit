using System;

namespace GameKit.Core
{
    // LLM の中継が受け取った要求。応答を VoiceLlmJson.ReadResponse で確かめるのに、ゲームが送った文法と候補を組み直して持つ。
    public sealed class VoiceLlmRequest
    {
        public VoiceLlmRequest(string text, VoiceGrammar grammar, VoiceCandidates candidates)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Grammar = grammar ?? throw new ArgumentNullException(nameof(grammar));
            Candidates = candidates ?? throw new ArgumentNullException(nameof(candidates));
        }

        public string Text { get; }

        // 要求には閾値などの照合の調整値が無いので、それらは既定値になる。応答の検証は使わない。
        public VoiceGrammar Grammar { get; }

        public VoiceCandidates Candidates { get; }
    }
}

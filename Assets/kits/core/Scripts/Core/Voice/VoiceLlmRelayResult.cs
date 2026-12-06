using System;

namespace GameKit.Core
{
    public sealed class VoiceLlmRelayResult
    {
        public VoiceLlmRelayResult(VoiceMatch match, string failure)
        {
            Match = match ?? throw new ArgumentNullException(nameof(match));
            Failure = string.IsNullOrWhiteSpace(failure) ? null : failure;
        }

        // 届かない・待ちきれない・壊れた応答のときも、断った結果 (Source は Llm) を持つ。
        public VoiceMatch Match { get; }

        // 中継とのやりとりがうまくいかなかったわけ。中継が答えたなら、断った結果でも null。
        public string Failure { get; }
    }
}

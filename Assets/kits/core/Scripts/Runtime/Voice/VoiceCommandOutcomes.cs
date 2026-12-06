using System;

namespace GameKit.Runtime
{
    public static class VoiceCommandOutcomes
    {
        // 結果を文言キーの後ろに付ける名前にする。enum の名前を変えても、ゲームが書いた文言キーが外れないよう、ここに書いて固定する。
        public static string KeyOf(VoiceCommandOutcome outcome)
        {
            switch (outcome)
            {
                case VoiceCommandOutcome.Accepted:
                    return "accepted";
                case VoiceCommandOutcome.Refused:
                    return "refused";
                case VoiceCommandOutcome.NoSpeech:
                    return "noSpeech";
                case VoiceCommandOutcome.NoGrammar:
                    return "noGrammar";
                case VoiceCommandOutcome.RecognizerUnavailable:
                    return "recognizerUnavailable";
                case VoiceCommandOutcome.RecognizerFailed:
                    return "recognizerFailed";
                case VoiceCommandOutcome.Cancelled:
                    return "cancelled";
                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "not a voice command outcome");
            }
        }
    }
}

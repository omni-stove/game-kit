namespace Rts.Runtime
{
    // 声が命令まで届かなかった訳のうち、試合にしか無いものを、文言キーの後ろに付ける名前にする。認識の結果の名前は VoiceCommandOutcomes.KeyOf。
    public static class VoiceHeard
    {
        // 試合が終わった後に話したとき。VoiceCommandOutcome には無いので、ここで足す。
        public const string MatchEndedKey = "matchEnded";
    }
}

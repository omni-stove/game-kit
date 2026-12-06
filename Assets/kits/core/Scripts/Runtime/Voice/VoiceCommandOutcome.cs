namespace GameKit.Runtime
{
    public enum VoiceCommandOutcome
    {
        // 文法か LLM で命令が決まった。
        Accepted,

        // 文字にはなったが、文法でも LLM でも命令が決まらなかった。
        Refused,

        // 認識はできたが、文字が空だった。
        NoSpeech,

        // 認識した言語の文法が無く、照合できなかった。
        NoGrammar,

        // 認識器が無いか使えない。
        RecognizerUnavailable,

        // 認識器が失敗を返したか、投げた。
        RecognizerFailed,

        // 部品を止めたなどで、途中で取り消した。
        Cancelled,
    }
}

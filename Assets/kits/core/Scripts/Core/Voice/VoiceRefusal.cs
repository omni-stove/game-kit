namespace GameKit.Core
{
    public enum VoiceRefusal
    {
        None,

        // どの命令の言い回しにも合わない。LLM への応答では、LLM が命令を選べなかったとき。
        UnknownPhrase,

        // 言い回しは合ったが、命令に要る枠が無い。
        MissingSlot,

        // 枠の文字がどの候補にも近くない。LLM への応答では、候補に無い Id を返したとき。
        UnknownValue,

        // 候補か命令が 2 つ以上同じくらいに近く、決められない。
        Ambiguous,

        TooLong,

        // LLM が文法に無い命令を返した。
        UnknownIntent,

        // LLM が命令に無い枠を返した。
        UnknownSlot,

        // LLM の応答が決めた形の JSON でない。
        InvalidResponse,

        // LLM の中継が決めた秒のうちに答えなかった。
        LlmTimeout,

        // LLM の中継に届かない、または中継か LLM が失敗を返した。
        LlmFailed,
    }
}

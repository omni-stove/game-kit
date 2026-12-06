namespace GameKit.Core
{
    public enum MessagePress
    {
        // 見せている台詞が無い。
        None,

        // 文字送りの途中だったので、全文を見せた。台詞はまだ送らない。
        ShowedAll,

        // 全文を見せ終えていたので、台詞を送る。
        Advance,

        // スキップの最中だったので、スキップだけを止めた。読み飛ばしたくない所で止めた押下で、その先まで送らないため。
        StoppedSkipping,
    }
}

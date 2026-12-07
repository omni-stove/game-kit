namespace GameKit.Core
{
    // JSON に一覧の項目を書かなかったときの読み方。
    public enum MissingList
    {
        // 「無し」と読む。
        Empty,

        // 書き忘れを空の一覧と取り違えないよう断る。
        Required,

        // null を返し、読む側に既定の一覧を使わせる。
        UseDefault,
    }
}

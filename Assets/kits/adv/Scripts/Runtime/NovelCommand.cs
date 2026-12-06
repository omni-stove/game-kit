namespace Adv.Runtime
{
    public enum NovelCommand
    {
        // 台詞を送る。選択肢を出している間は選んだものに決める。
        Advance,

        // 選択肢の 1 つ上、バックログの 1 つ古い台詞へ
        Up,

        // 選択肢の 1 つ下、バックログの 1 つ新しい台詞へ
        Down,

        Auto,

        // 既読の台詞だけを飛ばすスキップを入れ切りする。
        Skip,

        // バックログを開け閉めする。
        Backlog,

        // 開いているバックログを閉じる。
        Cancel,
    }
}

namespace GameKit.Core
{
    public enum StoryRunnerState
    {
        NotStarted,

        // 台詞を見せていて、Advance を待つ。
        Line,

        // 選択肢を見せていて、Choose を待つ。
        Choice,

        // Tick で待ちの秒が尽きるのを待つ。
        Waiting,

        // ゲームの命令が Resume を待つ。
        Suspended,

        Finished,
    }
}

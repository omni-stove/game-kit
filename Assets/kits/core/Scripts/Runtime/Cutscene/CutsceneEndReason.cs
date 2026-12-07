namespace GameKit.Runtime
{
    public enum CutsceneEndReason
    {
        Completed,
        Skipped,

        // ゲームが FastForward で終えた。遊ぶ人が飛ばした Skipped とは分ける。
        FastForwarded,
    }
}

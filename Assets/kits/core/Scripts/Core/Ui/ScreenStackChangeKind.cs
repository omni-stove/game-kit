namespace GameKit.Core
{
    public enum ScreenStackChangeKind
    {
        Push,

        Back,

        Replace,

        CloseAll,

        // すべて閉じてシーンを移る・ゲームを終える。行き先は ScreenStackChange.Transition
        Leave,
    }
}

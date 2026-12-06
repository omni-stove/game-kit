namespace GameKit.Core
{
    public enum StorySaveSlotStatus
    {
        Empty,

        Found,

        // 壊れた 1 つのスロットでセーブ画面の一覧全体を出せなくしないよう、例外にせずこの状態で返す。
        Corrupt,
    }
}

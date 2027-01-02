namespace GameKit.Core
{
    // 画面スタックに積んだ 1 枚。選んでいた位置は上に別の画面を積んでも残し、戻ったときに返す。
    public sealed class ScreenStackEntry
    {
        internal ScreenStackEntry(string screenId, bool showsBelow, int selected)
        {
            ScreenId = screenId;
            ShowsBelow = showsBelow;
            Selected = selected;
        }

        public string ScreenId { get; }

        // true なら、この画面を積んでも下の画面を見せたままにする (確認ダイアログやポーズの窓のように、後ろの画面の上に重ねる画面)。
        public bool ShowsBelow { get; }

        // 画面の中で選んでいる行の番号。何も選んでいなければ MenuFocus.None
        public int Selected { get; internal set; }
    }
}

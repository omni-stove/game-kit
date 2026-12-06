namespace Rpg.Runtime
{
    public enum ScreenCommand
    {
        // 一覧の 1 つ上へ
        Up,

        // 一覧の 1 つ下へ
        Down,

        // メニューでは前の仲間へ
        Left,

        // メニューでは次の仲間へ
        Right,

        // 指している項目に決める。戦闘の出来事を見せている間は次の出来事へ送る。
        Confirm,

        // 1 つ前の一覧へ戻る。戦闘では前の仲間の指示を選び直し、メニューの一番上では閉じる。
        Cancel,
    }
}

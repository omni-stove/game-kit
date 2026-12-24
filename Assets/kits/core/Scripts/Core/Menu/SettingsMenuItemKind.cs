namespace GameKit.Core
{
    public enum SettingsMenuItemKind
    {
        Resume,

        Open,

        Volume,

        Mute,

        Control,

        Accessibility,

        Toggle,

        // 割り当ての一覧はゲームの Input Actions で決まり JSON に書き並べられないので、並びの中で一覧に置き換わる場所としてだけ書く。
        Bindings,

        Binding,

        Reset,

        Back,

        // タイトルに戻るなど、何をするかはゲームが決めるので、決定では Id をゲームに渡すだけにする。
        Command,
    }
}

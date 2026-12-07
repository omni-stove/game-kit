namespace Adv.Runtime
{
    // 押したキーでなく操作の意味で渡すのは、どのキーに当てるかを input.json に任せ、EditMode のテストからも Play と同じ Tick を呼べるようにするため。
    // 同じ操作が画面ごとに違う働きをするのは、少ないキーで遊べるようにするため。
    public enum NovelCommand
    {
        Advance,
        Up,
        Down,
        Auto,
        Skip,
        Backlog,
        Cancel,
        Left,
        Right,
        Shake,
        Present,
        Menu,
        System,
    }
}

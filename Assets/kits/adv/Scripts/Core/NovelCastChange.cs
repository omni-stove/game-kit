namespace Adv.Core
{
    public enum NovelCastChange
    {
        None,

        // 立ち絵の無いところへ人物が出た。
        Entered,

        // 出ていた人物が下がり、別の人物が出た。
        Replaced,

        // 出ている人物の表情だけが替わった。
        Expression,

        // 出ていた人物が下がった。
        Exited,
    }
}

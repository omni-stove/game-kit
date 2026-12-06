namespace Adv.Core
{
    public enum InvestigationRefusal
    {
        None,

        // Start の前か、終えたか止めた後
        NotPlaying,

        // 調べたり話を聞いたりしたスクリプトがまだ流れている。
        Busy,

        UnknownPlace,

        // フラグの条件を満たさず、まだ移れない。
        Closed,

        AlreadyThere,

        // 今の場所に無いか、条件を満たさず出ていない調べる所
        UnknownSpot,

        // 指した位置にどの調べる所も無い。
        NothingThere,

        // 今の場所にいないか、条件を満たさず出ていない人物
        Absent,

        // その人物に無いか、条件を満たさず出ていない話題
        UnknownTopic,
    }
}

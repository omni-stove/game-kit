namespace GameKit.Core
{
    public enum RunRefusal
    {
        None,

        // 終わりの部屋に着いた後は進めない。
        Finished,

        // 今の部屋から道の無い部屋。
        NotLinked,

        // 報酬の候補に無い Id。
        UnknownReward,

        // 今見せている候補に無い報酬。
        NotOffered,

        // 1 周に取れる数に達した報酬。
        AtLimit,

        // 前提の報酬をまだ取っていない。
        MissingPrerequisite,

        // 周回の始まりに開いていなかった解放が要る。
        Locked,
    }
}

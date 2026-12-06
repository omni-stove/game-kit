namespace Arena.Core
{
    public enum DownState
    {
        Standing,
        Downed,
        GettingUp,
    }

    // DownMeter.Hit が被弾をどう受けたか。
    public enum DownHit
    {
        // 起き上がり無敵で当たらなかった。
        Missed,

        // 当たったが転ばなかった。転んでいる間の被弾もここに入る。
        Taken,

        // この被弾で転んだ。
        KnockedDown,
    }
}

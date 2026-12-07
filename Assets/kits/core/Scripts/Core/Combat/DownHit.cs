namespace GameKit.Core
{
    public enum DownHit
    {
        // 起き上がりの無敵で当たらなかった。
        Missed,

        // 当たったが転ばなかった。転んでいる間の被弾もここに入る。
        Taken,

        KnockedDown,
    }
}

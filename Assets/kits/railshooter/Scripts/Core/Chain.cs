namespace RailShooter.Core
{
    // ロックオンの 1 回の放ちで落とした敵の数と、それで足した点。放った追尾弾が全部当たるか尽きた歩で決まる。
    public readonly struct Chain
    {
        public Chain(int kills, int bonus)
        {
            Kills = kills;
            Bonus = bonus;
        }

        public int Kills { get; }

        public int Bonus { get; }
    }
}

namespace RailShooter.Core
{
    // ロックオンの 1 回の放ちで出した追尾弾の組。全部が当たるか尽きるまで、落とした数を数える。
    internal sealed class Volley
    {
        internal Volley(int shots)
        {
            ShotsLeft = shots;
        }

        internal int ShotsLeft { get; set; }

        internal int Kills { get; set; }
    }
}

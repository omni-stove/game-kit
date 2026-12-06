namespace Shmup.Core
{
    // 1 回の当たり判定の結果。Hits は自機の当たりの円に入った弾の数、Grazes はこの判定で初めてかすった弾の数。
    public readonly struct Contact
    {
        public Contact(int hits, int grazes)
        {
            Hits = hits;
            Grazes = grazes;
        }

        public int Hits { get; }

        public int Grazes { get; }

        public bool Hit => Hits > 0;
    }
}

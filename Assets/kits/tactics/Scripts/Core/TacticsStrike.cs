namespace Tactics.Core
{
    // 1 回の攻撃。反撃も攻める側と守る側を入れ替えた 1 回として出し、表示が攻撃と同じ扱いで見せられるようにする。
    public readonly struct TacticsStrike
    {
        public TacticsStrike(TacticsUnit attacker, TacticsUnit defender, int damage, bool isCounter)
        {
            Attacker = attacker;
            Defender = defender;
            Damage = damage;
            IsCounter = isCounter;
        }

        public TacticsUnit Attacker { get; }

        public TacticsUnit Defender { get; }

        public int Damage { get; }

        public bool IsCounter { get; }
    }
}

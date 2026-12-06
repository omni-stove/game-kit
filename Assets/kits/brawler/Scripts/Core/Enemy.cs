namespace Brawler.Core
{
    // 状態は Game だけが進めるので、書き換えは internal に閉じる。
    public sealed class Enemy
    {
        internal Enemy(int number, EnemySpec spec, int fighter, int section, int wave, bool boss)
        {
            Number = number;
            Spec = spec;
            Fighter = fighter;
            Section = section;
            Wave = wave;
            Boss = boss;
        }

        // 同じ種類の敵が何体いても、どれのことか分かるよう、出てきた順に数える。
        public int Number { get; }

        public EnemySpec Spec { get; }

        public int Fighter { get; }

        public int Section { get; }

        public int Wave { get; }

        public bool Boss { get; }

        public bool HasAttackRight { get; internal set; }

        public int Side { get; internal set; }

        public int Cooldown { get; internal set; }
    }
}

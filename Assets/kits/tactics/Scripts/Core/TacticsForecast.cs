namespace Tactics.Core
{
    // 攻める前に見せる結果。乱数を持たないので、予測がそのまま攻撃の結果になる。
    public readonly struct TacticsForecast
    {
        public TacticsForecast(int damage, bool kills, bool counters, int counterDamage, bool counterKills)
        {
            Damage = damage;
            Kills = kills;
            Counters = counters;
            CounterDamage = counterDamage;
            CounterKills = counterKills;
        }

        public int Damage { get; }

        public bool Kills { get; }

        public bool Counters { get; }

        public int CounterDamage { get; }

        public bool CounterKills { get; }
    }
}

namespace Rpg.Runtime
{
    // ダメージか回復の数。どこに出すかは BattlerId で敵の位置か仲間の行を引いて決める。
    public readonly struct DamagePopup
    {
        public DamagePopup(string battlerId, int amount, bool heal, bool critical, float age)
        {
            BattlerId = battlerId ?? string.Empty;
            Amount = amount;
            Heal = heal;
            Critical = critical;
            Age = age;
        }

        public string BattlerId { get; }

        public int Amount { get; }

        public bool Heal { get; }

        public bool Critical { get; }

        // 出してからの割合。0 で出たばかり、1 で消える。
        public float Age { get; }
    }
}

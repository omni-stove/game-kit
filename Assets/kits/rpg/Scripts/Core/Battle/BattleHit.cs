namespace Rpg.Core
{
    public sealed class BattleHit
    {
        public BattleHit(int amount, bool critical)
        {
            Amount = amount;
            Critical = critical;
        }

        public int Amount { get; }

        public bool Critical { get; }
    }
}

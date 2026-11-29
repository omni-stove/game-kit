namespace Tactics.Core
{
    // 移動範囲の 1 マス。そこへ着くまでの移動コストと、経路で 1 つ前のマス (出発のマスなら自分) を持つ。
    public readonly struct TacticsStep
    {
        public TacticsStep(int cost, TacticsCell previous)
        {
            Cost = cost;
            Previous = previous;
        }

        public int Cost { get; }

        public TacticsCell Previous { get; }
    }
}

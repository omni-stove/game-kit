namespace Tactics.Core
{
    // 敵 1 体の手。Target が null なら移動先で待機する。
    public sealed class TacticsPlan
    {
        public TacticsPlan(TacticsCell destination, TacticsUnit target = null)
        {
            Destination = destination;
            Target = target;
        }

        public TacticsCell Destination { get; }

        public TacticsUnit Target { get; }

        public bool HasTarget => Target != null;
    }
}

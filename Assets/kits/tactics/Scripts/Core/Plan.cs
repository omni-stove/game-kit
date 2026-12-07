using GameKit.Navigation;

namespace Tactics.Core
{
    // 敵 1 体の手。Target が null なら移動先で待機する。
    public sealed class Plan
    {
        public Plan(Cell destination, Unit target = null)
        {
            Destination = destination;
            Target = target;
        }

        public Cell Destination { get; }

        public Unit Target { get; }

        public bool HasTarget => Target != null;
    }
}

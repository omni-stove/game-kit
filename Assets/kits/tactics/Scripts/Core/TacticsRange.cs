using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    // 1 体の移動範囲。Steps には味方のマスのような「通れるが止まれない」マスも入れ、止まれるマスは Stops に分ける。
    // 通り抜けたマスを Steps から外すと、その先のマスの経路が辿れなくなるため。
    public sealed class TacticsRange
    {
        private readonly HashSet<TacticsCell> _stops;

        internal TacticsRange(TacticsCell origin, Dictionary<TacticsCell, TacticsStep> steps, List<TacticsCell> stops)
        {
            Origin = origin;
            Steps = new ReadOnlyDictionary<TacticsCell, TacticsStep>(steps);
            Stops = new ReadOnlyCollection<TacticsCell>(stops);
            _stops = new HashSet<TacticsCell>(stops);
        }

        public TacticsCell Origin { get; }

        public IReadOnlyDictionary<TacticsCell, TacticsStep> Steps { get; }

        // 行ごとに左から並べる。表示と AI が同じ順でマスを見るようにするため。
        public IReadOnlyList<TacticsCell> Stops { get; }

        public int Count => Stops.Count;

        public bool CanStop(TacticsCell cell)
        {
            return _stops.Contains(cell);
        }

        // 出発のマスから cell までを、両端を含めて返す。止まれないマスなら null。
        public IReadOnlyList<TacticsCell> PathTo(TacticsCell cell)
        {
            if (!CanStop(cell))
            {
                return null;
            }

            var path = new List<TacticsCell> { cell };
            var current = cell;
            while (current != Origin)
            {
                current = Steps[current].Previous;
                path.Add(current);
            }

            path.Reverse();
            return path.AsReadOnly();
        }
    }
}

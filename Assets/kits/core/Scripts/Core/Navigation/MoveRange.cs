using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Navigation
{
    // 1 体の移動範囲。Steps には味方のマスのような「通れるが止まれない」マスも入れ、止まれるマスは Stops に分ける。
    // 通り抜けたマスを Steps から外すと、その先のマスの経路が辿れなくなるため。
    public sealed class MoveRange
    {
        private readonly HashSet<Cell> _stops;

        internal MoveRange(Cell origin, Dictionary<Cell, PathStep> steps, List<Cell> stops)
        {
            Origin = origin;
            Steps = new ReadOnlyDictionary<Cell, PathStep>(steps);
            Stops = new ReadOnlyCollection<Cell>(stops);
            _stops = new HashSet<Cell>(stops);
        }

        public Cell Origin { get; }

        public IReadOnlyDictionary<Cell, PathStep> Steps { get; }

        // 行ごとに左から並べる。表示と AI が同じ順でマスを見るようにするため。
        public IReadOnlyList<Cell> Stops { get; }

        public int Count => Stops.Count;

        public bool CanStop(Cell cell)
        {
            return _stops.Contains(cell);
        }

        // 出発のマスから cell までを、両端を含めて返す。止まれないマスなら null。
        public IReadOnlyList<Cell> PathTo(Cell cell)
        {
            if (!CanStop(cell))
            {
                return null;
            }

            var path = new List<Cell> { cell };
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

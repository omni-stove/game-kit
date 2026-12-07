using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Navigation
{
    // 位置を持たずに受け取るのは、押し合いなど道の外の仕組みでも動く体が、その位置から道の続きをたどれるようにするため。
    public sealed class PathFollower
    {
        private readonly List<Vector2> _points = new List<Vector2>();

        public PathFollower(IEnumerable<Vector2> points, int nextIndex = 0)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            foreach (var point in points)
            {
                _points.Add(SpecGuard.Finite(point, nameof(points)));
            }

            if (nextIndex < 0 || nextIndex > _points.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(nextIndex), nextIndex, "nextIndex must be between 0 and the number of points");
            }

            NextIndex = nextIndex;
        }

        public IReadOnlyList<Vector2> Points => _points;

        public int NextIndex { get; private set; }

        public bool Finished => NextIndex >= _points.Count;

        // 届く点は残りの距離が 0 でも通り過ぎるので、同じ点が続いても 1 刻みで抜ける。
        // 断られた点の手前で止めて道を引き直すかを呼び手に任せるのは、ふさがれたときの扱いがゲームごとに違うため。
        public PathFollowStatus Advance(ref Vector2 position, float distance, Func<Vector2, bool> canEnter = null)
        {
            SpecGuard.Finite(position, nameof(position));
            var budget = SpecGuard.NonNegativeFinite(distance, nameof(distance));
            while (NextIndex < _points.Count)
            {
                var to = _points[NextIndex];
                if (canEnter != null && !canEnter(to))
                {
                    return PathFollowStatus.Blocked;
                }

                var offset = to - position;
                var gap = offset.Length();
                if (gap <= budget)
                {
                    position = to;
                    budget -= gap;
                    NextIndex++;
                    continue;
                }

                position += offset * (budget / gap);
                return PathFollowStatus.Moving;
            }

            return PathFollowStatus.Arrived;
        }
    }
}

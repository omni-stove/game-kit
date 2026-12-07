using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class ProximityGrid
    {
        private const int _none = -1;

        // マスごとの先頭と、ユニットごとの次を持つ連結リストにして、Add と Clear で配列を作り直さずに済ませる。
        private readonly int[] _head;
        private readonly int[] _next;
        private readonly int[] _ids;
        private readonly Vector3[] _positions;
        private readonly int[] _cellOf;

        public ProximityGrid(CrowdSpec spec = null)
        {
            Spec = spec ?? CrowdSpec.Default;
            _head = new int[Spec.NeighborColumns * Spec.NeighborRows];
            _next = new int[Spec.MaxUnits];
            _ids = new int[Spec.MaxUnits];
            _positions = new Vector3[Spec.MaxUnits];
            _cellOf = new int[Spec.MaxUnits];
            for (var i = 0; i < _head.Length; i++)
            {
                _head[i] = _none;
            }
        }

        public CrowdSpec Spec { get; }

        public int Count { get; private set; }

        public int Capacity => _ids.Length;

        public void Clear()
        {
            for (var i = 0; i < Count; i++)
            {
                _head[_cellOf[i]] = _none;
            }

            Count = 0;
        }

        // 上限を超えたら入れずに false を返し、どのユニットを落としたかを呼ぶ側が決められるようにする。
        public bool Add(int id, Vector3 position)
        {
            MinimapContact.RequireFinite(position, nameof(position));
            if (Count == _ids.Length)
            {
                return false;
            }

            var cell = CellOf(position.X, position.Z);
            var slot = Count++;
            _ids[slot] = id;
            _positions[slot] = position;
            _cellOf[slot] = cell;
            _next[slot] = _head[cell];
            _head[cell] = slot;
            return true;
        }

        public int Query(Vector3 center, float radius, ProximityHit[] results)
        {
            return Query(center, radius, results, null);
        }

        public int Query(Vector3 center, float radius, ProximityHit[] results, int excludeId)
        {
            return Query(center, radius, results, (int?)excludeId);
        }

        // 半径の内のユニットから近い順に results の長さまでを詰め、詰めた数を返す。詰める順は距離順とは限らない。
        // results は呼ぶ側が持ち回り、問い合わせごとに配列を作らない。
        private int Query(Vector3 center, float radius, ProximityHit[] results, int? excludeId)
        {
            MinimapContact.RequireFinite(center, nameof(center));
            SpecGuard.NonNegativeFinite(radius, nameof(radius));
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            if (Count == 0 || results.Length == 0)
            {
                return 0;
            }

            var firstColumn = ColumnOf(center.X - radius);
            var lastColumn = ColumnOf(center.X + radius);
            var firstRow = RowOf(center.Z - radius);
            var lastRow = RowOf(center.Z + radius);
            var radiusSquared = radius * radius;
            var found = 0;
            var farthest = 0;
            for (var row = firstRow; row <= lastRow; row++)
            {
                for (var column = firstColumn; column <= lastColumn; column++)
                {
                    for (var slot = _head[row * Spec.NeighborColumns + column]; slot != _none; slot = _next[slot])
                    {
                        if (excludeId.HasValue && _ids[slot] == excludeId.Value)
                        {
                            continue;
                        }

                        var position = _positions[slot];
                        var dx = position.X - center.X;
                        var dz = position.Z - center.Z;
                        var distanceSquared = dx * dx + dz * dz;
                        if (distanceSquared > radiusSquared)
                        {
                            continue;
                        }

                        var hit = new ProximityHit(_ids[slot], position, distanceSquared);
                        if (found < results.Length)
                        {
                            results[found] = hit;
                            if (distanceSquared > results[farthest].DistanceSquared)
                            {
                                farthest = found;
                            }

                            found++;
                            continue;
                        }

                        // 格子の走査順で満杯になった後も、より近い相手が後のマスに居れば取りこぼさないよう、いちばん遠い相手と入れ替える。
                        if (distanceSquared >= results[farthest].DistanceSquared)
                        {
                            continue;
                        }

                        results[farthest] = hit;
                        farthest = FarthestOf(results);
                    }
                }
            }

            return found;
        }

        private static int FarthestOf(ProximityHit[] results)
        {
            var farthest = 0;
            for (var i = 1; i < results.Length; i++)
            {
                if (results[i].DistanceSquared > results[farthest].DistanceSquared)
                {
                    farthest = i;
                }
            }

            return farthest;
        }

        // 格子の外のユニットは端のマスに入れ、外へ押し出されたユニットも近くの検索から漏らさない。
        private int CellOf(float x, float z)
        {
            return RowOf(z) * Spec.NeighborColumns + ColumnOf(x);
        }

        private int ColumnOf(float x)
        {
            return Clamp(Math.Floor(((double)x - Spec.OriginX) / Spec.NeighborCellSize), Spec.NeighborColumns);
        }

        private int RowOf(float z)
        {
            return Clamp(Math.Floor(((double)z - Spec.OriginZ) / Spec.NeighborCellSize), Spec.NeighborRows);
        }

        private static int Clamp(double value, int count)
        {
            return value < 0 ? 0 : value >= count ? count - 1 : (int)value;
        }
    }
}

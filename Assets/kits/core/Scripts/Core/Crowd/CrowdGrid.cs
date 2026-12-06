using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class CrowdGrid
    {
        public const float DefaultCost = 1f;

        private readonly bool[] _blocked;
        private readonly float[] _cost;
        private readonly float[] _height;
        private readonly bool[] _blocksSight;

        public CrowdGrid(CrowdSpec spec = null)
        {
            Spec = spec ?? CrowdSpec.Default;
            _blocked = new bool[Spec.CellCount];
            _cost = new float[Spec.CellCount];
            _height = new float[Spec.CellCount];
            _blocksSight = new bool[Spec.CellCount];
            for (var i = 0; i < _cost.Length; i++)
            {
                _cost[i] = DefaultCost;
            }
        }

        public CrowdSpec Spec { get; }

        public int Columns => Spec.Columns;

        public int Rows => Spec.Rows;

        // 流れ場は通れるかとコストだけで決まるので、高さや視線を切るかの書き換えでは進めず、作り直しを起こさない。
        public int PathVersion { get; private set; }

        public bool Contains(int column, int row)
        {
            return column >= 0 && column < Spec.Columns && row >= 0 && row < Spec.Rows;
        }

        public bool TryCellOf(Vector3 position, out int column, out int row)
        {
            MinimapContact.RequireFinite(position, nameof(position));
            var x = Math.Floor(((double)position.X - Spec.OriginX) / Spec.CellSize);
            var z = Math.Floor(((double)position.Z - Spec.OriginZ) / Spec.CellSize);
            if (x < 0 || x >= Spec.Columns || z < 0 || z >= Spec.Rows)
            {
                column = -1;
                row = -1;
                return false;
            }

            column = (int)x;
            row = (int)z;
            return true;
        }

        public Vector3 CellCenter(int column, int row)
        {
            var index = IndexOf(column, row);
            return new Vector3(
                (float)(Spec.OriginX + (column + 0.5) * Spec.CellSize),
                _height[index],
                (float)(Spec.OriginZ + (row + 0.5) * Spec.CellSize));
        }

        public bool IsPassable(int column, int row)
        {
            return !_blocked[IndexOf(column, row)];
        }

        public float CostOf(int column, int row)
        {
            return _cost[IndexOf(column, row)];
        }

        public float HeightOf(int column, int row)
        {
            return _height[IndexOf(column, row)];
        }

        public bool BlocksSight(int column, int row)
        {
            return _blocksSight[IndexOf(column, row)];
        }

        public void SetPassable(int column, int row, bool passable)
        {
            var index = IndexOf(column, row);
            if (_blocked[index] != passable)
            {
                return;
            }

            _blocked[index] = !passable;
            PathVersion++;
        }

        // 1 より小さいコストを許すと、遠回りの道が近道より安く見え、流れ場がまっすぐ向かわなくなる。
        public void SetCost(int column, int row, float cost)
        {
            var index = IndexOf(column, row);
            if (!(cost >= 1f) || float.IsInfinity(cost))
            {
                throw new ArgumentOutOfRangeException(nameof(cost), cost, nameof(cost) + " must be at least 1 and finite");
            }

            if (_cost[index] == cost)
            {
                return;
            }

            _cost[index] = cost;
            PathVersion++;
        }

        public void SetHeight(int column, int row, float height)
        {
            var index = IndexOf(column, row);
            if (float.IsNaN(height) || float.IsInfinity(height))
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, nameof(height) + " must be finite");
            }

            _height[index] = height;
        }

        public void SetBlocksSight(int column, int row, bool blocksSight)
        {
            _blocksSight[IndexOf(column, row)] = blocksSight;
        }

        public void SetWall(int column, int row, bool wall)
        {
            SetPassable(column, row, !wall);
            SetBlocksSight(column, row, wall);
        }

        internal int IndexOf(int column, int row)
        {
            if (column < 0 || column >= Spec.Columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, "column must be within the grid");
            }

            if (row < 0 || row >= Spec.Rows)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, "row must be within the grid");
            }

            return row * Spec.Columns + column;
        }

        internal bool IsPassableAt(int index)
        {
            return !_blocked[index];
        }

        internal float CostAt(int index)
        {
            return _cost[index];
        }

        internal float HeightAt(int index)
        {
            return _height[index];
        }

        internal bool BlocksSightAt(int index)
        {
            return _blocksSight[index];
        }
    }
}

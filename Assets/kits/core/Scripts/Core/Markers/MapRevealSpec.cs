using System;

namespace GameKit.Core
{
    public sealed class MapRevealSpec
    {
        public const float DefaultCellSize = 10f;
        public const float DefaultRevealRadius = 30f;
        public const float DefaultOriginX = -500f;
        public const float DefaultOriginZ = -500f;
        public const int DefaultColumns = 100;
        public const int DefaultRows = 100;

        // 探索済みはマス 1 つを 1 ビットで保存するので、セーブ 1 件が数百 KB を超えないようマスの数を抑える。
        public const int MaxCells = 1 << 20;

        public static MapRevealSpec Default { get; } = new MapRevealSpec();

        public MapRevealSpec(
            float cellSize = DefaultCellSize,
            float revealRadius = DefaultRevealRadius,
            float originX = DefaultOriginX,
            float originZ = DefaultOriginZ,
            int columns = DefaultColumns,
            int rows = DefaultRows)
        {
            CellSize = SpecGuard.PositiveFinite(cellSize, nameof(cellSize));
            RevealRadius = SpecGuard.NonNegativeFinite(revealRadius, nameof(revealRadius));
            OriginX = Finite(originX, nameof(originX));
            OriginZ = Finite(originZ, nameof(originZ));
            Columns = SpecGuard.AtLeast(columns, 1, nameof(columns));
            Rows = SpecGuard.AtLeast(rows, 1, nameof(rows));
            if ((long)columns * rows > MaxCells)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(rows), rows, FormattableString.Invariant($"columns x rows must be at most {MaxCells}, but is {(long)columns * rows}"));
            }
        }

        public float CellSize { get; }

        public float RevealRadius { get; }

        public float OriginX { get; }

        public float OriginZ { get; }

        public int Columns { get; }

        public int Rows { get; }

        public int CellCount => Columns * Rows;

        public override string ToString()
        {
            return FormattableString.Invariant(
                $"cell={CellSize:0.##} radius={RevealRadius:0.##} origin=({OriginX:0.##}, {OriginZ:0.##}) grid={Columns}x{Rows}");
        }

        private static float Finite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }
}

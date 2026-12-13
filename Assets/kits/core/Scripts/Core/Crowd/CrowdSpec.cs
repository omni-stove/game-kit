using System;

namespace GameKit.Core
{
    public sealed class CrowdSpec
    {
        public const float DefaultCellSize = 1f;
        public const float DefaultOriginX = 0f;
        public const float DefaultOriginZ = 0f;
        public const int DefaultColumns = 64;
        public const int DefaultRows = 64;
        public const int DefaultMaxFlowFields = 8;
        public const float DefaultSightRadius = 8f;
        public const float DefaultEyeHeight = 1.5f;
        public const float DefaultNeighborCellSize = 2f;
        public const int DefaultMaxUnits = 1024;
        public const float DefaultSeparationRadius = 1f;
        public const float DefaultSeparationStrength = 1f;
        public const int DefaultMaxNeighbors = 16;
        public const int DefaultMaxFlowFieldBuildsPerUpdate = 0;
        public const int DefaultMaxSightLooksPerUpdate = 0;

        // 流れ場と視界は陣営や目的地ごとにマスの数だけ配列を持つので、1 つの格子が数 MB を超えないようマスの数を抑える。
        public const int MaxCells = 1 << 20;

        public static CrowdSpec Default { get; } = new CrowdSpec();

        public CrowdSpec(
            float cellSize = DefaultCellSize,
            float originX = DefaultOriginX,
            float originZ = DefaultOriginZ,
            int columns = DefaultColumns,
            int rows = DefaultRows,
            int maxFlowFields = DefaultMaxFlowFields,
            float sightRadius = DefaultSightRadius,
            float eyeHeight = DefaultEyeHeight,
            float neighborCellSize = DefaultNeighborCellSize,
            int maxUnits = DefaultMaxUnits,
            float separationRadius = DefaultSeparationRadius,
            float separationStrength = DefaultSeparationStrength,
            int maxNeighbors = DefaultMaxNeighbors,
            int maxFlowFieldBuildsPerUpdate = DefaultMaxFlowFieldBuildsPerUpdate,
            int maxSightLooksPerUpdate = DefaultMaxSightLooksPerUpdate)
        {
            CellSize = SpecGuard.PositiveFinite(cellSize, nameof(cellSize));
            OriginX = SpecGuard.Finite(originX, nameof(originX));
            OriginZ = SpecGuard.Finite(originZ, nameof(originZ));
            Columns = SpecGuard.AtLeast(columns, 1, nameof(columns));
            Rows = SpecGuard.AtLeast(rows, 1, nameof(rows));
            if ((long)columns * rows > MaxCells)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(rows), rows, FormattableString.Invariant($"columns x rows must be at most {MaxCells}, but is {(long)columns * rows}"));
            }

            MaxFlowFields = SpecGuard.AtLeast(maxFlowFields, 1, nameof(maxFlowFields));
            SightRadius = SpecGuard.NonNegativeFinite(sightRadius, nameof(sightRadius));
            EyeHeight = SpecGuard.NonNegativeFinite(eyeHeight, nameof(eyeHeight));
            NeighborCellSize = SpecGuard.PositiveFinite(neighborCellSize, nameof(neighborCellSize));
            NeighborColumns = NeighborCount(columns * (double)cellSize, neighborCellSize);
            NeighborRows = NeighborCount(rows * (double)cellSize, neighborCellSize);
            if ((long)NeighborColumns * NeighborRows > MaxCells)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(neighborCellSize),
                    neighborCellSize,
                    FormattableString.Invariant($"the neighbor grid must have at most {MaxCells} cells, but has {(long)NeighborColumns * NeighborRows}"));
            }

            MaxUnits = SpecGuard.AtLeast(maxUnits, 1, nameof(maxUnits));
            SeparationRadius = SpecGuard.NonNegativeFinite(separationRadius, nameof(separationRadius));
            SeparationStrength = SpecGuard.NonNegativeFinite(separationStrength, nameof(separationStrength));
            MaxNeighbors = SpecGuard.AtLeast(maxNeighbors, 1, nameof(maxNeighbors));
            MaxFlowFieldBuildsPerUpdate = SpecGuard.AtLeast(maxFlowFieldBuildsPerUpdate, 0, nameof(maxFlowFieldBuildsPerUpdate));
            MaxSightLooksPerUpdate = SpecGuard.AtLeast(maxSightLooksPerUpdate, 0, nameof(maxSightLooksPerUpdate));
        }

        public float CellSize { get; }

        public float OriginX { get; }

        public float OriginZ { get; }

        public int Columns { get; }

        public int Rows { get; }

        public int CellCount => Columns * Rows;

        public int MaxFlowFields { get; }

        public float SightRadius { get; }

        public float EyeHeight { get; }

        public float NeighborCellSize { get; }

        public int NeighborColumns { get; }

        public int NeighborRows { get; }

        public int MaxUnits { get; }

        public float SeparationRadius { get; }

        public float SeparationStrength { get; }

        public int MaxNeighbors { get; }

        // FlowFieldCache が 1 回の更新で作る流れ場の数の上限。0 なら上限なし。
        public int MaxFlowFieldBuildsPerUpdate { get; }

        // VisionGrid が 1 回の更新で視界を計算する見る側 (ユニットや建物) の数の上限。0 なら上限なし。
        public int MaxSightLooksPerUpdate { get; }

        public override string ToString()
        {
            return FormattableString.Invariant(
                $"cell={CellSize:0.##} origin=({OriginX:0.##}, {OriginZ:0.##}) grid={Columns}x{Rows} sight={SightRadius:0.##} neighbors={NeighborColumns}x{NeighborRows} units={MaxUnits}");
        }

        private static int NeighborCount(double extent, float neighborCellSize)
        {
            var count = Math.Ceiling(extent / neighborCellSize);
            return count < 1 ? 1 : count > int.MaxValue ? int.MaxValue : (int)count;
        }
    }
}

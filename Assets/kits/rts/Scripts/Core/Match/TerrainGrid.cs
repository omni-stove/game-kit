using System;
using GameKit.Core;

namespace Rts.Core
{
    // マップの地形をマスごとの種類に引いたもの。試合の間は変わらない。
    public sealed class TerrainGrid
    {
        private readonly TerrainSpec[] _cells;

        public TerrainGrid(MapSpec map, IdTable<TerrainSpec> terrain)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            Width = map.Width;
            Height = map.Height;
            _cells = new TerrainSpec[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    _cells[(y * Width) + x] = terrain.Find(map.TerrainIdAt(new Cell(x, y)));
                }
            }
        }

        public int Width { get; }

        public int Height { get; }

        public bool Contains(Cell cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
        }

        public TerrainSpec At(Cell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "the cell is outside the map");
            }

            return _cells[(cell.Y * Width) + cell.X];
        }

        // 外のマスは通れないものとして扱う。動かす側が端で毎回範囲を確かめずに済むようにするため。
        public bool IsPassable(Cell cell)
        {
            return Contains(cell) && At(cell).Passable;
        }

        public bool IsBuildable(Cell cell)
        {
            return Contains(cell) && At(cell).Buildable;
        }
    }
}

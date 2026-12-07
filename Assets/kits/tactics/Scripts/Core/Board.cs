using System;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 地図の各マスの地形を先に引いておく。移動範囲を探すたびに凡例と目録を文字列で引き直さないため。
    public sealed class Board
    {
        private readonly TerrainSpec[] _terrain;

        public Board(MapSpec map, TerrainCatalog terrain)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            Width = map.Width;
            Height = map.Height;
            _terrain = new TerrainSpec[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var cell = new Cell(x, y);
                    var id = map.TerrainIdAt(cell);
                    if (!terrain.Contains(id))
                    {
                        throw new ArgumentException("the map uses terrain '" + id + "' at " + cell + ", which is not in the terrain", nameof(terrain));
                    }

                    _terrain[(y * Width) + x] = terrain.Find(id);
                }
            }
        }

        public MapSpec Map { get; }

        public int Width { get; }

        public int Height { get; }

        public bool Contains(Cell cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
        }

        public TerrainSpec TerrainAt(Cell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "the cell is outside the board");
            }

            return _terrain[(cell.Y * Width) + cell.X];
        }

        public int MoveCost(Cell cell)
        {
            return TerrainAt(cell).MoveCost;
        }

        // 盤の外を「通れない」と答えるのは、隣のマスを探す側が端を別に確かめずに済むようにするため。
        public bool IsPassable(Cell cell)
        {
            return Contains(cell) && _terrain[(cell.Y * Width) + cell.X].Passable;
        }
    }
}

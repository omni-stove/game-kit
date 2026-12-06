using System;
using GameKit.Core;

namespace Platformer.Core
{
    // 列は右へ、行は上へ数える。(0, 0) のマスは左下の角が原点にある。
    public sealed class TileGrid
    {
        private readonly Tile[] _tiles;

        public TileGrid(int columns, int rows, float tileSize = 1f)
        {
            Columns = SpecGuard.AtLeast(columns, 1, nameof(columns));
            Rows = SpecGuard.AtLeast(rows, 1, nameof(rows));
            TileSize = SpecGuard.PositiveFinite(tileSize, nameof(tileSize));
            _tiles = new Tile[checked(Columns * Rows)];
        }

        public int Columns { get; }

        public int Rows { get; }

        public float TileSize { get; }

        public float Width => Columns * TileSize;

        public float Height => Rows * TileSize;

        // 格子の外は何も無いとして返す。部屋の端から出たら次の部屋へ移すので、外を壁にすると出られなくなる。
        public Tile this[int column, int row]
        {
            get => Contains(column, row) ? _tiles[(row * Columns) + column] : Tile.Empty;
            set
            {
                if (!Contains(column, row))
                {
                    throw new ArgumentOutOfRangeException(nameof(column), "(" + column + ", " + row + ") is outside the " + Columns + "x" + Rows + " grid");
                }

                if (!Enum.IsDefined(typeof(Tile), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "not a defined Tile");
                }

                _tiles[(row * Columns) + column] = value;
            }
        }

        public bool Contains(int column, int row)
        {
            return column >= 0 && column < Columns && row >= 0 && row < Rows;
        }

        public void Fill(int column, int row, int columns, int rows, Tile tile)
        {
            for (var r = row; r < row + rows; r++)
            {
                for (var c = column; c < column + columns; c++)
                {
                    this[c, r] = tile;
                }
            }
        }

        // 境目ちょうどの座標は上・右のマスに入れる。
        public int IndexOf(float coordinate)
        {
            var index = Math.Floor(coordinate / TileSize);
            return index <= int.MinValue ? int.MinValue : index >= int.MaxValue ? int.MaxValue : (int)index;
        }
    }
}

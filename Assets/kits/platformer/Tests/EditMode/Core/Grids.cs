using System;

namespace Platformer.Core.Tests
{
    // テストの格子を絵で書く。上の行が格子の上。# は固い床、- はすり抜け床、^ はとげ、. は何も無い。
    internal static class Grids
    {
        public static TileGrid From(params string[] rows)
        {
            var grid = new TileGrid(rows[0].Length, rows.Length);
            for (var i = 0; i < rows.Length; i++)
            {
                if (rows[i].Length != grid.Columns)
                {
                    throw new ArgumentException("every row must be " + grid.Columns + " tiles wide", nameof(rows));
                }

                var row = rows.Length - 1 - i;
                for (var column = 0; column < grid.Columns; column++)
                {
                    grid[column, row] = TileOf(rows[i][column]);
                }
            }

            return grid;
        }

        // 1 行目を固い床にした、空の広い部屋。
        public static TileGrid Floor(int columns, int rows)
        {
            var grid = new TileGrid(columns, rows);
            grid.Fill(0, 0, columns, 1, Tile.Solid);
            return grid;
        }

        private static Tile TileOf(char c)
        {
            switch (c)
            {
                case '#':
                    return Tile.Solid;
                case '-':
                    return Tile.Platform;
                case '^':
                    return Tile.Spike;
                case '.':
                    return Tile.Empty;
                default:
                    throw new ArgumentException("unknown tile '" + c + "'", nameof(c));
            }
        }
    }
}

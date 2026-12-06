using System;
using System.Collections.Generic;

namespace Platformer.Core
{
    // 部屋のタイルを文字の行で書く読み方。上の行が格子の上で、見たままの絵で部屋を書けるようにする。
    public static class TileText
    {
        public const char Empty = '.';
        public const char Solid = '#';
        public const char Platform = '-';
        public const char Spike = '^';

        public static TileGrid Parse(IReadOnlyList<string> rows, float tileSize = 1f)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (rows.Count == 0)
            {
                throw new ArgumentException("a room needs at least one row of tiles", nameof(rows));
            }

            var columns = rows[0]?.Length ?? 0;
            if (columns == 0)
            {
                throw new ArgumentException("row 0 of the tiles is empty", nameof(rows));
            }

            var grid = new TileGrid(columns, rows.Count, tileSize);
            for (var i = 0; i < rows.Count; i++)
            {
                var text = rows[i];
                if (text == null || text.Length != columns)
                {
                    throw new ArgumentException(
                        "row " + i + " of the tiles is " + (text?.Length ?? 0) + " tiles wide, but row 0 is " + columns, nameof(rows));
                }

                var row = rows.Count - 1 - i;
                for (var column = 0; column < columns; column++)
                {
                    if (!TryTileOf(text[column], out var tile))
                    {
                        throw new ArgumentException(
                            "row " + i + " column " + column + " of the tiles is '" + text[column] + "', which is not one of "
                            + Solid + " " + Platform + " " + Spike + " " + Empty,
                            nameof(rows));
                    }

                    grid[column, row] = tile;
                }
            }

            return grid;
        }

        public static bool TryTileOf(char c, out Tile tile)
        {
            switch (c)
            {
                case Empty:
                    tile = Tile.Empty;
                    return true;
                case Solid:
                    tile = Tile.Solid;
                    return true;
                case Platform:
                    tile = Tile.Platform;
                    return true;
                case Spike:
                    tile = Tile.Spike;
                    return true;
                default:
                    tile = Tile.Empty;
                    return false;
            }
        }
    }
}

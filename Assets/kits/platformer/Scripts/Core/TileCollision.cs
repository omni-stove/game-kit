using System;
using GameKit.World;

namespace Platformer.Core
{
    // 横と縦を別々に動かして止める。両方を一度に動かすと、角に当たったときにどちらの面で止まったかが決まらないため。
    // 動く道のりにかかる列・行を端から順に全部見るので、1 刻みでマスより長く動いてもすり抜けない。
    public static class TileCollision
    {
        // 境目ちょうどに接している面を「重なり」と取り違えないための幅。マスの大きさに対する割合。
        private const float _edgeFraction = 1e-4f;

        public static Aabb2 Move(TileGrid grid, Aabb2 box, float dx, float dy, out BoxContacts contacts)
        {
            return Move(grid, box, dx, dy, out contacts, out _);
        }

        // とげは当たった面の向きとは別に返す。とげはこの kit のマスの種類で、core の BoxContacts は面の向きだけを持つため。
        public static Aabb2 Move(TileGrid grid, Aabb2 box, float dx, float dy, out BoxContacts contacts, out bool spike)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (!WorldGeometry.IsFinite(dx))
            {
                throw new ArgumentOutOfRangeException(nameof(dx), dx, "dx must be finite");
            }

            if (!WorldGeometry.IsFinite(dy))
            {
                throw new ArgumentOutOfRangeException(nameof(dy), dy, "dy must be finite");
            }

            contacts = BoxContacts.None;
            spike = false;
            box = MoveX(grid, box, dx, ref contacts, ref spike);
            return MoveY(grid, box, dy, ref contacts, ref spike);
        }

        // 動かさずに、その向きへ動かしたら当たるかを見る。壁ずりや壁ジャンプで壁に接しているかを知るのに使う。
        public static BoxContacts Probe(TileGrid grid, Aabb2 box, float dx, float dy)
        {
            Move(grid, box, dx, dy, out var contacts);
            return contacts;
        }

        private static Aabb2 MoveX(TileGrid grid, Aabb2 box, float dx, ref BoxContacts contacts, ref bool spike)
        {
            if (dx == 0f)
            {
                return box;
            }

            var edge = grid.TileSize * _edgeFraction;
            var rowLow = Math.Max(grid.IndexOf(box.Bottom + edge), 0);
            var rowHigh = Math.Min(grid.IndexOf(box.Top - edge), grid.Rows - 1);
            if (dx > 0f)
            {
                // 格子の外は何も無いので、見る列を格子の中に絞る。
                var first = Math.Max(grid.IndexOf(box.Right - edge) + 1, 0);
                var last = Math.Min(grid.IndexOf(box.Right + dx - edge), grid.Columns - 1);
                for (var column = first; column <= last; column++)
                {
                    var hit = InColumn(grid, column, rowLow, rowHigh);
                    if (hit != Tile.Empty)
                    {
                        contacts |= BoxContacts.Right;
                        spike |= hit == Tile.Spike;
                        return box.At((column * grid.TileSize) - box.Width, box.Bottom);
                    }
                }
            }
            else
            {
                var first = Math.Min(grid.IndexOf(box.Left + edge) - 1, grid.Columns - 1);
                var last = Math.Max(grid.IndexOf(box.Left + dx + edge), 0);
                for (var column = first; column >= last; column--)
                {
                    var hit = InColumn(grid, column, rowLow, rowHigh);
                    if (hit != Tile.Empty)
                    {
                        contacts |= BoxContacts.Left;
                        spike |= hit == Tile.Spike;
                        return box.At((column + 1) * grid.TileSize, box.Bottom);
                    }
                }
            }

            return box.Moved(dx, 0f);
        }

        private static Aabb2 MoveY(TileGrid grid, Aabb2 box, float dy, ref BoxContacts contacts, ref bool spike)
        {
            if (dy == 0f)
            {
                return box;
            }

            var edge = grid.TileSize * _edgeFraction;
            var columnLow = Math.Max(grid.IndexOf(box.Left + edge), 0);
            var columnHigh = Math.Min(grid.IndexOf(box.Right - edge), grid.Columns - 1);
            if (dy > 0f)
            {
                var first = Math.Max(grid.IndexOf(box.Top - edge) + 1, 0);
                var last = Math.Min(grid.IndexOf(box.Top + dy - edge), grid.Rows - 1);
                for (var row = first; row <= last; row++)
                {
                    var hit = InRow(grid, row, columnLow, columnHigh, false);
                    if (hit != Tile.Empty)
                    {
                        contacts |= BoxContacts.Above;
                        spike |= hit == Tile.Spike;
                        return box.At(box.Left, (row * grid.TileSize) - box.Height);
                    }
                }
            }
            else
            {
                // 足元より下の行だけを見るので、すり抜け床は上から落ちてきたときにだけ止める。
                var first = Math.Min(grid.IndexOf(box.Bottom + edge) - 1, grid.Rows - 1);
                var last = Math.Max(grid.IndexOf(box.Bottom + dy + edge), 0);
                for (var row = first; row >= last; row--)
                {
                    var hit = InRow(grid, row, columnLow, columnHigh, true);
                    if (hit != Tile.Empty)
                    {
                        contacts |= BoxContacts.Below;
                        spike |= hit == Tile.Spike;
                        return box.At(box.Left, (row + 1) * grid.TileSize);
                    }
                }
            }

            return box.Moved(0f, dy);
        }

        private static Tile InColumn(TileGrid grid, int column, int rowLow, int rowHigh)
        {
            var found = Tile.Empty;
            for (var row = rowLow; row <= rowHigh; row++)
            {
                found = Stronger(found, grid[column, row], false);
            }

            return found;
        }

        private static Tile InRow(TileGrid grid, int row, int columnLow, int columnHigh, bool platformsBlock)
        {
            var found = Tile.Empty;
            for (var column = columnLow; column <= columnHigh; column++)
            {
                found = Stronger(found, grid[column, row], platformsBlock);
            }

            return found;
        }

        // 止めるマスの中にとげが混じっていればとげを返し、固い床と並んでいても触れたことを知らせる。
        private static Tile Stronger(Tile found, Tile tile, bool platformsBlock)
        {
            if (tile == Tile.Spike)
            {
                return Tile.Spike;
            }

            if (found == Tile.Empty && (tile == Tile.Solid || (platformsBlock && tile == Tile.Platform)))
            {
                return Tile.Solid;
            }

            return found;
        }
    }
}

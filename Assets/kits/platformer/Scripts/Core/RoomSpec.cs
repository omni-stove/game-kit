using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Platformer.Core
{
    // 1 つの部屋。名前と見た目は表示の文や型を持たず、キーの文字列 (nameKey・visualId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class RoomSpec
    {
        private readonly string[] _tiles;
        private readonly Tile[,] _cells;

        public RoomSpec(
            string id,
            IReadOnlyList<string> tiles,
            string nameKey = null,
            string visualId = null,
            IReadOnlyList<ExitSpec> exits = null,
            IReadOnlyList<PickupSpec> pickups = null,
            IReadOnlyList<SavePointSpec> savePoints = null,
            IReadOnlyList<RoomEnemySpec> enemies = null)
        {
            Id = SpecGuard.RequiredReferenceId(id, nameof(id));
            if (tiles == null)
            {
                throw new ArgumentNullException(nameof(tiles));
            }

            _tiles = new string[tiles.Count];
            for (var i = 0; i < tiles.Count; i++)
            {
                _tiles[i] = tiles[i];
            }

            TileGrid grid;
            try
            {
                grid = TileText.Parse(_tiles);
            }
            catch (ArgumentException e)
            {
                throw new ArgumentException("room '" + Id + "': " + e.Message, nameof(tiles), e);
            }

            Columns = grid.Columns;
            Rows = grid.Rows;
            _cells = new Tile[Columns, Rows];
            for (var column = 0; column < Columns; column++)
            {
                for (var row = 0; row < Rows; row++)
                {
                    _cells[column, row] = grid[column, row];
                }
            }

            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Tiles = Array.AsReadOnly(_tiles);
            Exits = CheckExits(exits);
            Pickups = CheckSpots(pickups, p => p.At, p => p.Id, nameof(pickups), "pickup");
            SavePoints = CheckSpots(savePoints, p => p.At, p => p.Id, nameof(savePoints), "save point");
            Enemies = CheckSpots(enemies, e => e.At, null, nameof(enemies), "enemy");
            var open = CheckBorder();
            if (open != null)
            {
                throw new ArgumentException(open, nameof(tiles));
            }
        }

        public string Id { get; }

        // 書いたままのタイルの行。上の行が格子の上。
        public IReadOnlyList<string> Tiles { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public int Columns { get; }

        public int Rows { get; }

        public IReadOnlyList<ExitSpec> Exits { get; }

        public IReadOnlyList<PickupSpec> Pickups { get; }

        public IReadOnlyList<SavePointSpec> SavePoints { get; }

        public IReadOnlyList<RoomEnemySpec> Enemies { get; }

        public Tile TileAt(int column, int row)
        {
            return column >= 0 && column < Columns && row >= 0 && row < Rows ? _cells[column, row] : Tile.Empty;
        }

        // 入るたびに作り直すのは、TileGrid が書き換えられる型で、遊んでいる間の書き換えを次に入ったときに残さないため。
        public TileGrid CreateGrid(float tileSize)
        {
            var grid = new TileGrid(Columns, Rows, tileSize);
            for (var column = 0; column < Columns; column++)
            {
                for (var row = 0; row < Rows; row++)
                {
                    grid[column, row] = _cells[column, row];
                }
            }

            return grid;
        }

        public ExitSpec FindExit(string id)
        {
            foreach (var exit in Exits)
            {
                if (string.Equals(exit.Id, id, StringComparison.Ordinal))
                {
                    return exit;
                }
            }

            return null;
        }

        public SavePointSpec FindSavePoint(string id)
        {
            foreach (var point in SavePoints)
            {
                if (string.Equals(point.Id, id, StringComparison.Ordinal))
                {
                    return point;
                }
            }

            return null;
        }

        // その端で along を含む出口。どれも含まなければ、下の端以外はその端でいちばん近い出口を、下の端は null を返す。
        // 近いものを取るのは、出口の幅の境目ちょうどを体の真ん中が越えたときにも、つながった部屋へ移せるようにするため。
        public ExitSpec ExitAt(ExitSide side, float along)
        {
            ExitSpec nearest = null;
            var best = float.MaxValue;
            foreach (var exit in Exits)
            {
                if (exit.Side != side)
                {
                    continue;
                }

                if (exit.Spans(along))
                {
                    return exit;
                }

                var distance = along < exit.Start ? exit.Start - along : along - exit.End;
                // 下の端は底無しの穴があり得るので、出口の外から落ちたら出口へ寄せず負けにする。
                if (side != ExitSide.Down && distance < best)
                {
                    best = distance;
                    nearest = exit;
                }
            }

            return nearest;
        }

        private ReadOnlyCollection<ExitSpec> CheckExits(IReadOnlyList<ExitSpec> exits)
        {
            var list = new List<ExitSpec>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var exit in exits ?? Array.Empty<ExitSpec>())
            {
                if (exit == null)
                {
                    throw new ArgumentException("room '" + Id + "': exits must not contain null", nameof(exits));
                }

                if (!ids.Add(exit.Id))
                {
                    throw new ArgumentException("room '" + Id + "': exit id '" + exit.Id + "' is used by more than one exit", nameof(exits));
                }

                var edge = exit.IsVertical ? Columns : Rows;
                if (exit.End > edge)
                {
                    throw new ArgumentException(
                        "room '" + Id + "': exit '" + exit.Id + "' runs to " + exit.End + ", past the " + exit.Side + " edge of " + edge + " tiles", nameof(exits));
                }

                foreach (var other in list)
                {
                    if (other.Side == exit.Side && other.Start < exit.End && exit.Start < other.End)
                    {
                        throw new ArgumentException("room '" + Id + "': exits '" + other.Id + "' and '" + exit.Id + "' overlap", nameof(exits));
                    }
                }

                for (var i = exit.Start; i < exit.End; i++)
                {
                    var cell = EdgeCell(exit.Side, i);
                    if (TileAt(cell.Column, cell.Row) != Tile.Empty)
                    {
                        throw new ArgumentException(
                            "room '" + Id + "': exit '" + exit.Id + "' is blocked by the tile at " + cell + "; the tiles of an exit must be " + TileText.Empty,
                            nameof(exits));
                    }
                }

                list.Add(exit);
            }

            return new ReadOnlyCollection<ExitSpec>(list);
        }

        private ReadOnlyCollection<T> CheckSpots<T>(IReadOnlyList<T> items, Func<T, Spot> at, Func<T, string> id, string paramName, string what)
            where T : class
        {
            var list = new List<T>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items ?? Array.Empty<T>())
            {
                if (item == null)
                {
                    throw new ArgumentException("room '" + Id + "': " + paramName + " must not contain null", paramName);
                }

                if (id != null && !ids.Add(id(item)))
                {
                    throw new ArgumentException("room '" + Id + "': " + what + " id '" + id(item) + "' is used more than once", paramName);
                }

                var spot = at(item);
                if (spot.Column >= Columns || spot.Row >= Rows)
                {
                    throw new ArgumentException("room '" + Id + "': a " + what + " is at " + spot + ", outside the " + Columns + "x" + Rows + " tiles", paramName);
                }

                if (TileAt(spot.Column, spot.Row) == Tile.Solid || TileAt(spot.Column, spot.Row) == Tile.Spike)
                {
                    throw new ArgumentException("room '" + Id + "': a " + what + " is at " + spot + ", inside a wall", paramName);
                }

                list.Add(item);
            }

            return new ReadOnlyCollection<T>(list);
        }

        // 左右と上の端は、出口の他は固い床かとげで閉じる。格子の外は何も無いので、開いていると出口の無い所から部屋の外へ出られてしまう。
        // 下の端は開けてよく、出口の無い所から落ちると底無しの穴として負けにする。
        // 引数名 tiles で断るため、理由の文だけ返してコンストラクターが投げる。
        private string CheckBorder()
        {
            return CheckEdge(ExitSide.Left, Rows) ?? CheckEdge(ExitSide.Right, Rows) ?? CheckEdge(ExitSide.Up, Columns);
        }

        private string CheckEdge(ExitSide side, int length)
        {
            for (var i = 0; i < length; i++)
            {
                if (InExit(side, i))
                {
                    continue;
                }

                var cell = EdgeCell(side, i);
                var tile = TileAt(cell.Column, cell.Row);
                if (tile != Tile.Solid && tile != Tile.Spike)
                {
                    return "room '" + Id + "': the " + side + " edge is open at " + cell + " with no exit there; close it with "
                        + TileText.Solid + " or " + TileText.Spike + ", or add an exit";
                }
            }

            return null;
        }

        private bool InExit(ExitSide side, int index)
        {
            foreach (var exit in Exits)
            {
                if (exit.Side == side && index >= exit.Start && index < exit.End)
                {
                    return true;
                }
            }

            return false;
        }

        private Spot EdgeCell(ExitSide side, int index)
        {
            switch (side)
            {
                case ExitSide.Left:
                    return new Spot(0, index);
                case ExitSide.Right:
                    return new Spot(Columns - 1, index);
                case ExitSide.Up:
                    return new Spot(index, Rows - 1);
                default:
                    return new Spot(index, 0);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Rpg.Core
{
    // マップの地形と置いた物。Id は内容の maps のマップと同じにし、表示名や描き方はそちらが持つ。
    // 行は上から書き、1 文字が 1 マスで、文字の意味は凡例で決める。
    // 1 つのマスに置ける物は 1 つだけにする。重ねると、調べたときや踏んだときにどれが働くかを書き手が読み取れないため。
    public sealed class FieldMapSpec
    {
        private readonly int[] _cells;
        private readonly Dictionary<long, object> _placed = new Dictionary<long, object>();

        public FieldMapSpec(
            string id,
            IReadOnlyList<string> rows,
            IReadOnlyList<FieldTileSpec> legend,
            IReadOnlyList<FieldNpcSpec> npcs = null,
            IReadOnlyList<FieldThingSpec> things = null,
            IReadOnlyList<FieldChestSpec> chests = null,
            IReadOnlyList<FieldEntranceSpec> entrances = null,
            IReadOnlyList<FieldExitSpec> exits = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Legend = ContentGuard.List(legend, nameof(legend));
            var symbols = new Dictionary<char, int>();
            for (var i = 0; i < Legend.Count; i++)
            {
                if (symbols.ContainsKey(Legend[i].Symbol))
                {
                    throw new ArgumentException(nameof(legend) + " defines the symbol '" + Legend[i].Symbol + "' twice", nameof(legend));
                }

                symbols.Add(Legend[i].Symbol, i);
            }

            _cells = ReadRows(rows, symbols, out var width, out var height);
            Width = width;
            Height = height;
            Rows = Array.AsReadOnly(Copy(rows));

            Npcs = Unique(npcs, n => n.Id, nameof(npcs));
            Things = Unique(things, t => t.Id, nameof(things));
            Chests = Unique(chests, c => c.Id, nameof(chests));
            Entrances = Unique(entrances, e => e.Id, nameof(entrances));
            Exits = Unique(exits, e => e.Id, nameof(exits));

            foreach (var npc in Npcs)
            {
                Place(npc, npc.X, npc.Y, true, "npc '" + npc.Id + "'", nameof(npcs));
            }

            foreach (var thing in Things)
            {
                Place(thing, thing.X, thing.Y, !thing.Solid, "thing '" + thing.Id + "'", nameof(things));
            }

            foreach (var chest in Chests)
            {
                Place(chest, chest.X, chest.Y, false, "chest '" + chest.Id + "'", nameof(chests));
            }

            foreach (var entrance in Entrances)
            {
                Place(entrance, entrance.X, entrance.Y, true, "entrance '" + entrance.Id + "'", nameof(entrances));
            }

            foreach (var exit in Exits)
            {
                Place(exit, exit.X, exit.Y, true, "exit '" + exit.Id + "'", nameof(exits));
            }
        }

        public string Id { get; }

        public int Width { get; }

        public int Height { get; }

        public IReadOnlyList<string> Rows { get; }

        public IReadOnlyList<FieldTileSpec> Legend { get; }

        public IReadOnlyList<FieldNpcSpec> Npcs { get; }

        public IReadOnlyList<FieldThingSpec> Things { get; }

        public IReadOnlyList<FieldChestSpec> Chests { get; }

        public IReadOnlyList<FieldEntranceSpec> Entrances { get; }

        public IReadOnlyList<FieldExitSpec> Exits { get; }

        public bool Contains(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        // マップの外なら null
        public FieldTileSpec TileAt(int x, int y)
        {
            return Contains(x, y) ? Legend[_cells[(y * Width) + x]] : null;
        }

        public FieldThingSpec ThingAt(int x, int y) => At<FieldThingSpec>(x, y);

        public FieldChestSpec ChestAt(int x, int y) => At<FieldChestSpec>(x, y);

        public FieldExitSpec ExitAt(int x, int y) => At<FieldExitSpec>(x, y);

        public FieldEntranceSpec FindEntrance(string id) => SpecLists.FindById(Entrances, e => e.Id, id);

        public FieldExitSpec FindExit(string id) => SpecLists.FindById(Exits, e => e.Id, id);

        public FieldChestSpec FindChest(string id) => SpecLists.FindById(Chests, c => c.Id, id);

        public string FlagOf(FieldChestSpec chest)
        {
            if (chest == null)
            {
                throw new ArgumentNullException(nameof(chest));
            }

            return chest.Flag.Length > 0 ? chest.Flag : FieldChestSpec.DefaultFlag(Id, chest.Id);
        }

        private static long Key(int x, int y)
        {
            return ((long)y << 32) | (uint)x;
        }

        private static string[] Copy(IReadOnlyList<string> rows)
        {
            var copy = new string[rows.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = rows[i];
            }

            return copy;
        }

        private static int[] ReadRows(IReadOnlyList<string> rows, Dictionary<char, int> symbols, out int width, out int height)
        {
            if (rows == null || rows.Count == 0)
            {
                throw new ArgumentException(nameof(rows) + " must have at least one row", nameof(rows));
            }

            height = rows.Count;
            width = rows[0]?.Length ?? 0;
            if (width == 0)
            {
                throw new ArgumentException(nameof(rows) + " must not have an empty row", nameof(rows));
            }

            var cells = new int[width * height];
            for (var y = 0; y < height; y++)
            {
                var row = rows[y];
                if (row == null || row.Length != width)
                {
                    throw new ArgumentException(
                        nameof(rows) + " row " + y.ToString(CultureInfo.InvariantCulture) + " has " + (row?.Length ?? 0).ToString(CultureInfo.InvariantCulture)
                        + " characters, but the first row has " + width.ToString(CultureInfo.InvariantCulture),
                        nameof(rows));
                }

                for (var x = 0; x < width; x++)
                {
                    if (!symbols.TryGetValue(row[x], out var index))
                    {
                        throw new ArgumentException(
                            nameof(rows) + " row " + y.ToString(CultureInfo.InvariantCulture) + " column " + x.ToString(CultureInfo.InvariantCulture)
                            + " uses the symbol '" + row[x] + "', which is not in the legend",
                            nameof(rows));
                    }

                    cells[(y * width) + x] = index;
                }
            }

            return cells;
        }

        private static System.Collections.ObjectModel.ReadOnlyCollection<T> Unique<T>(IReadOnlyList<T> list, Func<T, string> idOf, string paramName)
            where T : class
        {
            return Array.AsReadOnly(SpecLists.UniqueById(list ?? Array.Empty<T>(), idOf, paramName));
        }

        private void Place(object placed, int x, int y, bool needsPassable, string what, string paramName)
        {
            var at = " at (" + x.ToString(CultureInfo.InvariantCulture) + ", " + y.ToString(CultureInfo.InvariantCulture) + ")";
            if (!Contains(x, y))
            {
                throw new ArgumentException(what + at + " is outside the " + Width + "x" + Height + " map", paramName);
            }

            if (needsPassable && !TileAt(x, y).Passable)
            {
                throw new ArgumentException(what + at + " stands on the symbol '" + TileAt(x, y).Symbol + "', which is not passable", paramName);
            }

            if (_placed.ContainsKey(Key(x, y)))
            {
                throw new ArgumentException(what + at + " shares its cell with another npc, thing, chest, entrance or exit", paramName);
            }

            _placed.Add(Key(x, y), placed);
        }

        private T At<T>(int x, int y)
            where T : class
        {
            return _placed.TryGetValue(Key(x, y), out var placed) ? placed as T : null;
        }
    }
}

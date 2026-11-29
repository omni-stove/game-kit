using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Tactics.Core
{
    // 盤は行の文字列と凡例 (1 文字 → 地形 Id) で書く。マスごとに地形を並べさせないのは、JSON を見ただけで盤の形が読めるようにするため。
    // 地形 Id が目録にあるか・置いたマスを通れるかは地形のファイルを見ないと分からないので、TacticsContent が確かめる。
    // 行・凡例・配置の 1 つを断るときは、引数名に項目のパス (rows[3]・legend.x・units[2].cell) を入れる。
    // 引数名だけでは何行目の誤りかが分からず、長い地図で直す場所を探させることになるため。
    public sealed class TacticsMapSpec
    {
        public static readonly IReadOnlyList<string> DefaultRows = Array.AsReadOnly(new[]
        {
            "..mm....ff..",
            ".fm..#...f..",
            "....##..m...",
            "..f....~~...",
            "~~..f..~~.f.",
            ".~~...f.....",
            "...m.....#..",
            "..ff..m..#f.",
            ".......f....",
            "..f.........",
        });

        public static readonly IReadOnlyDictionary<char, string> DefaultLegend = new ReadOnlyDictionary<char, string>(new Dictionary<char, string>
        {
            { '.', TacticsTerrainCatalog.PlainId },
            { 'f', TacticsTerrainCatalog.ForestId },
            { 'm', TacticsTerrainCatalog.MountainId },
            { '~', TacticsTerrainCatalog.WaterId },
            { '#', TacticsTerrainCatalog.WallId },
        });

        public static readonly IReadOnlyList<TacticsPlacement> DefaultUnits = Array.AsReadOnly(new[]
        {
            new TacticsPlacement(TacticsUnitCatalog.SwordsmanId, TacticsTeam.Player, new TacticsCell(3, 8)),
            new TacticsPlacement(TacticsUnitCatalog.LancerId, TacticsTeam.Player, new TacticsCell(5, 8)),
            new TacticsPlacement(TacticsUnitCatalog.ArcherId, TacticsTeam.Player, new TacticsCell(4, 9)),
            new TacticsPlacement(TacticsUnitCatalog.ArmorId, TacticsTeam.Player, new TacticsCell(6, 8)),
            new TacticsPlacement(TacticsUnitCatalog.SwordsmanId, TacticsTeam.Enemy, new TacticsCell(4, 1)),
            new TacticsPlacement(TacticsUnitCatalog.LancerId, TacticsTeam.Enemy, new TacticsCell(7, 1)),
            new TacticsPlacement(TacticsUnitCatalog.ArcherId, TacticsTeam.Enemy, new TacticsCell(2, 0)),
            new TacticsPlacement(TacticsUnitCatalog.ArcherId, TacticsTeam.Enemy, new TacticsCell(9, 0)),
            new TacticsPlacement(TacticsUnitCatalog.ArmorId, TacticsTeam.Enemy, new TacticsCell(6, 2)),
            new TacticsPlacement(TacticsUnitCatalog.SwordsmanId, TacticsTeam.Enemy, new TacticsCell(10, 2)),
        });

        public static readonly TacticsMapSpec Default = new TacticsMapSpec();

        private readonly string[] _terrain;

        public TacticsMapSpec(
            IEnumerable<string> rows = null,
            IReadOnlyDictionary<char, string> legend = null,
            IEnumerable<TacticsPlacement> units = null)
        {
            var legendCopy = new Dictionary<char, string>();
            foreach (var entry in legend ?? DefaultLegend)
            {
                var id = entry.Value == null ? string.Empty : entry.Value.Trim();
                if (id.Length == 0)
                {
                    throw new ArgumentException("legend '" + entry.Key + "' must name a terrain id", LegendPath(entry.Key));
                }

                legendCopy.Add(entry.Key, id);
            }

            Legend = new ReadOnlyDictionary<char, string>(legendCopy);

            var rowList = new List<string>();
            foreach (var row in rows ?? DefaultRows)
            {
                if (row == null)
                {
                    throw new ArgumentException("rows must not contain null", ElementPath(nameof(rows), rowList.Count));
                }

                rowList.Add(row);
            }

            if (rowList.Count == 0)
            {
                throw new ArgumentException("rows must list at least one row", nameof(rows));
            }

            Width = rowList[0].Length;
            Height = rowList.Count;
            if (Width == 0)
            {
                throw new ArgumentException("rows[0] must not be empty", ElementPath(nameof(rows), 0));
            }

            _terrain = new string[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                var row = rowList[y];
                if (row.Length != Width)
                {
                    throw new ArgumentException(
                        "rows[" + Text(y) + "] is " + Text(row.Length) + " cells wide, but rows[0] is " + Text(Width) + "; every row must be as wide",
                        ElementPath(nameof(rows), y));
                }

                for (var x = 0; x < Width; x++)
                {
                    if (!legendCopy.TryGetValue(row[x], out var terrainId))
                    {
                        throw new ArgumentException(
                            "rows[" + Text(y) + "] has '" + row[x] + "' at x " + Text(x) + ", which is not in the legend (" + string.Join(", ", legendCopy.Keys) + ")",
                            ElementPath(nameof(rows), y));
                    }

                    _terrain[(y * Width) + x] = terrainId;
                }
            }

            Rows = new ReadOnlyCollection<string>(rowList);

            var placements = new List<TacticsPlacement>();
            var taken = new HashSet<TacticsCell>();
            foreach (var placement in units ?? DefaultUnits)
            {
                var index = placements.Count;
                if (placement == null)
                {
                    throw new ArgumentException("units must not contain null", ElementPath(nameof(units), index));
                }

                var cellPath = ElementPath(nameof(units), index) + "." + TacticsMapJson.CellItem;
                if (!Contains(placement.Cell))
                {
                    throw new ArgumentException(
                        "units[" + Text(index) + "] is placed at " + placement.Cell + ", outside the " + Text(Width) + "x" + Text(Height) + " board",
                        cellPath);
                }

                if (!taken.Add(placement.Cell))
                {
                    throw new ArgumentException("units[" + Text(index) + "] is placed at " + placement.Cell + ", where another unit already is", cellPath);
                }

                placements.Add(placement);
            }

            Units = new ReadOnlyCollection<TacticsPlacement>(placements);
        }

        public IReadOnlyList<string> Rows { get; }

        public IReadOnlyDictionary<char, string> Legend { get; }

        public IReadOnlyList<TacticsPlacement> Units { get; }

        public int Width { get; }

        public int Height { get; }

        public bool Contains(TacticsCell cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
        }

        public string TerrainIdAt(TacticsCell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "the cell is outside the board");
            }

            return _terrain[(cell.Y * Width) + cell.X];
        }

        public static string ElementPath(string arrayName, int index)
        {
            return arrayName + "[" + Text(index) + "]";
        }

        public static string LegendPath(char symbol)
        {
            return TacticsMapJson.LegendItem + "." + symbol;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}

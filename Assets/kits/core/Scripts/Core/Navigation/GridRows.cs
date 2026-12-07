using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Navigation
{
    // 盤を行の文字列と凡例 (1 文字 → 値) で書かせる。マスごとに値を並べさせないのは、JSON を見ただけで盤の形が読めるようにするため。
    // 1 つを断るときは、引数名に項目のパス (rows[3]・legend.x) を入れる。引数名だけでは長い盤で直す場所を探させるため。
    public static class GridRows
    {
        public static string ElementPath(string arrayName, int index)
        {
            return arrayName + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }

        public static string LegendPath(string legendName, char symbol)
        {
            return legendName + "." + symbol;
        }

        // 凡例の値を前後の空白を除いた Id にそろえる。空の Id は、どのマスの値も決まらないので断る。
        public static Dictionary<char, string> ReadIdLegend(IEnumerable<KeyValuePair<char, string>> legend, string legendName, string idName)
        {
            if (legend == null)
            {
                throw new ArgumentNullException(nameof(legend));
            }

            var copy = new Dictionary<char, string>();
            foreach (var entry in legend)
            {
                var id = string.IsNullOrWhiteSpace(entry.Value) ? string.Empty : entry.Value.Trim();
                if (id.Length == 0)
                {
                    throw new ArgumentException(
                        legendName + " '" + entry.Key + "' must name a " + idName, LegendPath(legendName, entry.Key));
                }

                copy.Add(entry.Key, id);
            }

            return copy;
        }

        public static CellGrid<T> Read<T>(IEnumerable<string> rows, IReadOnlyDictionary<char, T> legend, string rowsName)
        {
            if (!TryRead(rows, legend, out var grid, out var problem))
            {
                throw problem.ToException(rowsName);
            }

            return grid;
        }

        // 行が無い・null の行・空の先頭行・幅のそろわない行・凡例に無い文字を、この順に先頭から探す。
        public static bool TryRead<T>(
            IEnumerable<string> rows,
            IReadOnlyDictionary<char, T> legend,
            out CellGrid<T> grid,
            out GridRowsProblem problem)
        {
            if (legend == null)
            {
                throw new ArgumentNullException(nameof(legend));
            }

            grid = null;
            var rowList = new List<string>();
            if (rows != null)
            {
                foreach (var row in rows)
                {
                    if (row == null)
                    {
                        var firstWidth = rowList.Count > 0 ? rowList[0].Length : 0;
                        problem = new GridRowsProblem(GridRowsProblemKind.NullRow, rowList.Count, 0, firstWidth, 0, default, null);
                        return false;
                    }

                    rowList.Add(row);
                }
            }

            if (rowList.Count == 0)
            {
                problem = new GridRowsProblem(GridRowsProblemKind.NoRows, 0, 0, 0, 0, default, null);
                return false;
            }

            var width = rowList[0].Length;
            var height = rowList.Count;
            if (width == 0)
            {
                problem = new GridRowsProblem(GridRowsProblemKind.EmptyRow, 0, 0, 0, 0, default, null);
                return false;
            }

            var cells = new T[width * height];
            for (var y = 0; y < height; y++)
            {
                var row = rowList[y];
                if (row.Length != width)
                {
                    problem = new GridRowsProblem(GridRowsProblemKind.UnevenRow, y, 0, width, row.Length, default, null);
                    return false;
                }

                for (var x = 0; x < width; x++)
                {
                    if (!legend.TryGetValue(row[x], out var value))
                    {
                        problem = new GridRowsProblem(GridRowsProblemKind.UnknownSymbol, y, x, width, 0, row[x], Symbols(legend));
                        return false;
                    }

                    cells[(y * width) + x] = value;
                }
            }

            grid = new CellGrid<T>(width, height, rowList, cells);
            problem = default;
            return true;
        }

        private static string Symbols<T>(IReadOnlyDictionary<char, T> legend)
        {
            var symbols = new List<string>();
            foreach (var entry in legend)
            {
                symbols.Add(entry.Key.ToString());
            }

            return string.Join(", ", symbols);
        }
    }
}

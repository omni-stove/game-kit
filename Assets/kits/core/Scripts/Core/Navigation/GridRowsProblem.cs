using System;
using System.Globalization;

namespace GameKit.Navigation
{
    // 行の文字列から盤を作れなかった理由。例外の文面を変えたいゲームが、何行目の何が悪いかを読み取って自分の文面を作れるよう、文面と分けて持つ。
    public readonly struct GridRowsProblem
    {
        internal GridRowsProblem(GridRowsProblemKind kind, int row, int column, int width, int rowWidth, char symbol, string symbols)
        {
            Kind = kind;
            Row = row;
            Column = column;
            Width = width;
            RowWidth = rowWidth;
            Symbol = symbol;
            Symbols = symbols ?? string.Empty;
        }

        public GridRowsProblemKind Kind { get; }

        // 問題のある行。NoRows では 0。
        public int Row { get; }

        // UnknownSymbol で凡例に無い文字のある位置。ほかでは 0。
        public int Column { get; }

        // 先頭の行の幅。先頭の行が無いか null なら 0。
        public int Width { get; }

        // UnevenRow で幅のそろわない行の幅。ほかでは 0。
        public int RowWidth { get; }

        // UnknownSymbol で凡例に無い文字。
        public char Symbol { get; }

        // UnknownSymbol で凡例にある文字を ", " でつないだもの。
        public string Symbols { get; }

        public string ParamName(string rowsName)
        {
            switch (Kind)
            {
                case GridRowsProblemKind.NullRow:
                case GridRowsProblemKind.EmptyRow:
                case GridRowsProblemKind.UnevenRow:
                case GridRowsProblemKind.UnknownSymbol:
                    return GridRows.ElementPath(rowsName, Row);
                default:
                    return rowsName;
            }
        }

        public string Message(string rowsName)
        {
            var row = GridRows.ElementPath(rowsName, Row);
            switch (Kind)
            {
                case GridRowsProblemKind.NoRows:
                    return rowsName + " must list at least one row";
                case GridRowsProblemKind.NullRow:
                    return rowsName + " must not contain null";
                case GridRowsProblemKind.EmptyRow:
                    return row + " must not be empty";
                case GridRowsProblemKind.UnevenRow:
                    return row + " is " + Text(RowWidth) + " cells wide, but " + GridRows.ElementPath(rowsName, 0) + " is " + Text(Width)
                        + "; every row must be as wide";
                case GridRowsProblemKind.UnknownSymbol:
                    return row + " has '" + Symbol + "' at x " + Text(Column) + ", which is not in the legend (" + Symbols + ")";
                default:
                    return string.Empty;
            }
        }

        public ArgumentException ToException(string rowsName)
        {
            if (Kind == GridRowsProblemKind.None)
            {
                throw new InvalidOperationException("there is no problem to report");
            }

            return new ArgumentException(Message(rowsName), ParamName(rowsName));
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}

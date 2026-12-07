using System;
using System.Collections.Generic;

namespace GameKit.Navigation
{
    // マスごとの値を行優先で並べた長方形の盤。作った後は変わらない。
    public sealed class CellGrid<T>
    {
        private readonly T[] _cells;

        public CellGrid(int width, int height, IReadOnlyList<string> rows, T[] cells)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "width must be positive");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be positive");
            }

            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            if (cells.Length != width * height)
            {
                throw new ArgumentException("cells must hold width x height values", nameof(cells));
            }

            Width = width;
            Height = height;
            Rows = rows == null ? Array.AsReadOnly(Array.Empty<string>()) : Array.AsReadOnly(Copy(rows));
            _cells = (T[])cells.Clone();
        }

        public int Width { get; }

        public int Height { get; }

        // 盤を書いた行の文字列。行から作っていない盤では空。
        public IReadOnlyList<string> Rows { get; }

        public bool Contains(Cell cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;
        }

        public T At(Cell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "the cell is outside the grid");
            }

            return _cells[(cell.Y * Width) + cell.X];
        }

        // 外のマスは条件に合わないものとして扱う。隣のマスを調べる側が端を別に確かめずに済むようにするため。
        public bool Is(Cell cell, Func<T, bool> predicate)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }

            return Contains(cell) && predicate(_cells[(cell.Y * Width) + cell.X]);
        }

        // 地形の Id を地形の種類に引き直すときのように、マスごとの値を一度に置き換える。
        public CellGrid<TResult> Select<TResult>(Func<T, Cell, TResult> selector)
        {
            if (selector == null)
            {
                throw new ArgumentNullException(nameof(selector));
            }

            var cells = new TResult[_cells.Length];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var index = (y * Width) + x;
                    cells[index] = selector(_cells[index], new Cell(x, y));
                }
            }

            return new CellGrid<TResult>(Width, Height, Rows, cells);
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
    }
}

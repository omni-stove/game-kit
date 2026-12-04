using System;
using System.Globalization;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class MapReveal
    {
        public const byte SaveVersion = 1;

        // 版 1 バイトと列数・行数の 4 バイトずつを先に置き、格子の大きさが変わったセーブを別の格子へ読み違えないようにする。
        private const int _headerLength = 9;

        private readonly byte[] _bits;

        public MapReveal(MapRevealSpec spec = null)
        {
            Spec = spec ?? MapRevealSpec.Default;
            _bits = new byte[ByteCount(Spec)];
        }

        public MapRevealSpec Spec { get; }

        public int RevealedCount { get; private set; }

        public float RevealedFraction => (float)RevealedCount / Spec.CellCount;

        public bool TryCellOf(Vector3 position, out int column, out int row)
        {
            MinimapContact.RequireFinite(position, nameof(position));
            var x = Math.Floor(((double)position.X - Spec.OriginX) / Spec.CellSize);
            var z = Math.Floor(((double)position.Z - Spec.OriginZ) / Spec.CellSize);
            if (x < 0 || x >= Spec.Columns || z < 0 || z >= Spec.Rows)
            {
                column = -1;
                row = -1;
                return false;
            }

            column = (int)x;
            row = (int)z;
            return true;
        }

        public Vector3 CellCenter(int column, int row)
        {
            RequireCell(column, row);
            return new Vector3(
                (float)(Spec.OriginX + (column + 0.5) * Spec.CellSize),
                0f,
                (float)(Spec.OriginZ + (row + 0.5) * Spec.CellSize));
        }

        public bool IsRevealed(int column, int row)
        {
            RequireCell(column, row);
            var index = IndexOf(column, row);
            return (_bits[index >> 3] & (1 << (index & 7))) != 0;
        }

        public bool IsRevealed(Vector3 position)
        {
            return TryCellOf(position, out var column, out var row) && IsRevealed(column, row);
        }

        // 中心が半径の内にあるマスを探索済みにする。半径がマスより小さくても立っているマスは必ず開く。
        public int Reveal(Vector3 position)
        {
            MinimapContact.RequireFinite(position, nameof(position));
            var radius = (double)Spec.RevealRadius;
            var cell = (double)Spec.CellSize;
            var minColumn = Math.Floor((position.X - radius - Spec.OriginX) / cell);
            var maxColumn = Math.Floor((position.X + radius - Spec.OriginX) / cell);
            var minRow = Math.Floor((position.Z - radius - Spec.OriginZ) / cell);
            var maxRow = Math.Floor((position.Z + radius - Spec.OriginZ) / cell);
            if (maxColumn < 0 || minColumn >= Spec.Columns || maxRow < 0 || minRow >= Spec.Rows)
            {
                return 0;
            }

            var firstColumn = (int)Math.Max(minColumn, 0);
            var lastColumn = (int)Math.Min(maxColumn, Spec.Columns - 1);
            var firstRow = (int)Math.Max(minRow, 0);
            var lastRow = (int)Math.Min(maxRow, Spec.Rows - 1);
            var hasOwn = TryCellOf(position, out var ownColumn, out var ownRow);
            var radiusSquared = radius * radius;
            var revealed = 0;
            for (var row = firstRow; row <= lastRow; row++)
            {
                var dz = Spec.OriginZ + (row + 0.5) * cell - position.Z;
                for (var column = firstColumn; column <= lastColumn; column++)
                {
                    var dx = Spec.OriginX + (column + 0.5) * cell - position.X;
                    var own = hasOwn && column == ownColumn && row == ownRow;
                    if ((own || dx * dx + dz * dz <= radiusSquared) && Set(IndexOf(column, row)))
                    {
                        revealed++;
                    }
                }
            }

            RevealedCount += revealed;
            return revealed;
        }

        public void Clear()
        {
            Array.Clear(_bits, 0, _bits.Length);
            RevealedCount = 0;
        }

        public string ToBase64()
        {
            var data = new byte[_headerLength + _bits.Length];
            data[0] = SaveVersion;
            WriteInt(data, 1, Spec.Columns);
            WriteInt(data, 5, Spec.Rows);
            Buffer.BlockCopy(_bits, 0, data, _headerLength, _bits.Length);
            return Convert.ToBase64String(data);
        }

        // 読めないときは今の探索済みを残し、壊れたセーブで開いた地図を消さない。
        public bool TryRestore(string text, out string problem)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                problem = "the saved map reveal is empty";
                return false;
            }

            byte[] data;
            try
            {
                data = Convert.FromBase64String(text.Trim());
            }
            catch (FormatException e)
            {
                problem = "the saved map reveal is not Base64: " + e.Message;
                return false;
            }

            if (data.Length < _headerLength)
            {
                problem = "the saved map reveal is too short to have a header";
                return false;
            }

            if (data[0] != SaveVersion)
            {
                problem = "the saved map reveal has an unknown version " + data[0].ToString(CultureInfo.InvariantCulture);
                return false;
            }

            var columns = ReadInt(data, 1);
            var rows = ReadInt(data, 5);
            if (columns != Spec.Columns || rows != Spec.Rows)
            {
                problem = FormattableString.Invariant(
                    $"the saved map reveal is for a {columns}x{rows} grid, but the map is {Spec.Columns}x{Spec.Rows}");
                return false;
            }

            if (data.Length != _headerLength + _bits.Length)
            {
                problem = FormattableString.Invariant(
                    $"the saved map reveal has {data.Length - _headerLength} bytes of cells, but a {columns}x{rows} grid needs {_bits.Length}");
                return false;
            }

            // 格子の外を指す余りのビットが立っていると探索済みの数が実際のマスと合わなくなるので、書き換えられたものとして断る。
            var spare = _bits.Length * 8 - Spec.CellCount;
            if (spare > 0 && (data[data.Length - 1] >> (8 - spare)) != 0)
            {
                problem = "the saved map reveal marks cells outside the grid";
                return false;
            }

            Buffer.BlockCopy(data, _headerLength, _bits, 0, _bits.Length);
            var count = 0;
            foreach (var b in _bits)
            {
                count += CountBits(b);
            }

            RevealedCount = count;
            problem = null;
            return true;
        }

        private static int ByteCount(MapRevealSpec spec)
        {
            return (spec.CellCount + 7) / 8;
        }

        private int IndexOf(int column, int row)
        {
            return row * Spec.Columns + column;
        }

        private bool Set(int index)
        {
            var mask = (byte)(1 << (index & 7));
            if ((_bits[index >> 3] & mask) != 0)
            {
                return false;
            }

            _bits[index >> 3] |= mask;
            return true;
        }

        private void RequireCell(int column, int row)
        {
            if (column < 0 || column >= Spec.Columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, "column must be within the grid");
            }

            if (row < 0 || row >= Spec.Rows)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, "row must be within the grid");
            }
        }

        private static int CountBits(byte value)
        {
            var count = 0;
            for (var v = (int)value; v != 0; v &= v - 1)
            {
                count++;
            }

            return count;
        }

        // BitConverter は機械のバイト順に従うので、どの機械で書いたセーブも同じ並びになるよう手で詰める。
        private static void WriteInt(byte[] data, int offset, int value)
        {
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
            data[offset + 2] = (byte)(value >> 16);
            data[offset + 3] = (byte)(value >> 24);
        }

        private static int ReadInt(byte[] data, int offset)
        {
            return data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24);
        }
    }
}

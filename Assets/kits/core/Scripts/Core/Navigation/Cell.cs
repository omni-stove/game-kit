using System;
using System.Globalization;
using System.Numerics;

namespace GameKit.Navigation
{
    // 格子の 1 マス。X は行の中の何文字目、Y は rows の何行目 (どちらも 0 始まり) で、JSON に書く位置と同じ数にそろえる。
    public readonly struct Cell : IEquatable<Cell>
    {
        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        // 連続の座標はマスの幅を 1 として持つので、マスの中心を (x + 0.5, y + 0.5) とする。
        public Vector2 Center => new Vector2(X + 0.5f, Y + 0.5f);

        public static bool operator ==(Cell left, Cell right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(Cell left, Cell right)
        {
            return !left.Equals(right);
        }

        public static Cell Containing(Vector2 position)
        {
            return new Cell((int)Math.Floor(position.X), (int)Math.Floor(position.Y));
        }

        // 縦横の歩数 (マンハッタン距離)。斜めを 1 と数える距離が要る盤は、呼び手が数える。
        public int DistanceTo(Cell other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        }

        public bool Equals(Cell other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is Cell other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((X * 397) ^ Y);
        }

        public override string ToString()
        {
            return "(" + X.ToString(CultureInfo.InvariantCulture) + ", " + Y.ToString(CultureInfo.InvariantCulture) + ")";
        }
    }
}

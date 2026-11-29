using System;
using System.Globalization;

namespace Tactics.Core
{
    // 盤のマス。X は行の中の何文字目、Y は地図の rows の何行目 (どちらも 0 始まり) で、JSON に書く位置と同じ数にそろえる。
    public readonly struct TacticsCell : IEquatable<TacticsCell>
    {
        public TacticsCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public static bool operator ==(TacticsCell left, TacticsCell right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TacticsCell left, TacticsCell right)
        {
            return !left.Equals(right);
        }

        // 射程も移動の 1 歩も縦横だけで数えるので、斜めを 1 と数える距離は持たない。
        public int DistanceTo(TacticsCell other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        }

        public bool Equals(TacticsCell other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is TacticsCell other && Equals(other);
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

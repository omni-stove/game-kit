using System;
using System.Globalization;

namespace GameKit.Core
{
    // 距離で決めた見た目の段。Level は詳細度の番号 (0 が最も細かい) で、Visible が false なら描かない。
    public readonly struct DetailStep : IEquatable<DetailStep>
    {
        public DetailStep(int level, bool visible)
        {
            Level = SpecGuard.NonNegative(level, nameof(level));
            Visible = visible;
            Known = true;
        }

        // まだ 1 度も決めていない段。次の段を決めるとき、境目の幅を効かせずに距離だけで決める。
        public static DetailStep Unknown => default;

        public int Level { get; }

        public bool Visible { get; }

        public bool Known { get; }

        public static bool operator ==(DetailStep left, DetailStep right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(DetailStep left, DetailStep right)
        {
            return !left.Equals(right);
        }

        public bool Equals(DetailStep other)
        {
            return Level == other.Level && Visible == other.Visible && Known == other.Known;
        }

        public override bool Equals(object obj)
        {
            return obj is DetailStep other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (Level * 4) + (Visible ? 2 : 0) + (Known ? 1 : 0);
        }

        public override string ToString()
        {
            return Known ? (Visible ? "level " + Level.ToString(CultureInfo.InvariantCulture) : "hidden") : "unknown";
        }
    }
}

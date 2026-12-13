using System;

namespace GameKit.Cloth
{
    public readonly struct ClothBakedFrame : IEquatable<ClothBakedFrame>
    {
        public ClothBakedFrame(int from, int to, float blend)
        {
            From = from;
            To = to;
            Blend = blend;
        }

        public int From { get; }

        public int To { get; }

        public float Blend { get; }

        public bool Equals(ClothBakedFrame other)
        {
            return From == other.From && To == other.To && Blend.Equals(other.Blend);
        }

        public override bool Equals(object obj)
        {
            return obj is ClothBakedFrame other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(From, To, Blend);
        }

        public override string ToString()
        {
            return $"{From}->{To} ({Blend})";
        }
    }
}

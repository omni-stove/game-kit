using System;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public readonly struct ClothTexelFill : IEquatable<ClothTexelFill>
    {
        public ClothTexelFill(int2 target, int2 source)
        {
            Target = target;
            Source = source;
        }

        public int2 Target { get; }

        public int2 Source { get; }

        public bool Equals(ClothTexelFill other)
        {
            return Target.Equals(other.Target) && Source.Equals(other.Source);
        }

        public override bool Equals(object obj)
        {
            return obj is ClothTexelFill other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (Target.GetHashCode() * 397) ^ Source.GetHashCode();
        }

        public override string ToString()
        {
            return $"{Target} <- {Source}";
        }
    }
}

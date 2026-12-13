using System;

namespace GameKit.Core
{
    public sealed class NoiseCombineSpec : NoiseNodeSpec
    {
        public const float DefaultAmount = 0.5f;

        public NoiseCombineSpec(NoiseNodeKind type, NoiseNodeSpec a, NoiseNodeSpec b, float amount = DefaultAmount, NoiseNodeSpec mask = null)
        {
            if (!IsCombine(SpecGuard.Defined(type, nameof(type))))
            {
                throw new ArgumentOutOfRangeException(nameof(type), type, "type must be Add, Multiply, Min, Max or Blend");
            }

            if (type != NoiseNodeKind.Blend && mask != null)
            {
                throw new ArgumentException("mask is only for Blend", nameof(mask));
            }

            Operation = type;
            A = a ?? throw new ArgumentNullException(nameof(a));
            B = b ?? throw new ArgumentNullException(nameof(b));
            Amount = SpecGuard.Fraction(amount, nameof(amount));
            Mask = mask;
        }

        public NoiseNodeKind Operation { get; }

        public NoiseNodeSpec A { get; }

        public NoiseNodeSpec B { get; }

        public float Amount { get; }

        public NoiseNodeSpec Mask { get; }

        public override NoiseNodeKind Kind => Operation;

        public static bool IsCombine(NoiseNodeKind kind)
        {
            return kind == NoiseNodeKind.Add
                || kind == NoiseNodeKind.Multiply
                || kind == NoiseNodeKind.Min
                || kind == NoiseNodeKind.Max
                || kind == NoiseNodeKind.Blend;
        }
    }
}

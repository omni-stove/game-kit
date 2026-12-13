using System;

namespace GameKit.Core
{
    public sealed class NoiseBasisSpec : NoiseNodeSpec
    {
        public const float DefaultFrequency = FastNoiseLite.DefaultFrequency;
        public const NoiseCellularDistance DefaultDistanceFunction = FastNoiseLite.DefaultCellularDistance;
        public const NoiseCellularReturn DefaultReturnType = FastNoiseLite.DefaultCellularReturn;
        public const float DefaultJitter = FastNoiseLite.DefaultCellularJitter;

        public NoiseBasisSpec(
            NoiseType type,
            float frequency = DefaultFrequency,
            int seedOffset = 0,
            NoiseRotation3D rotation3D = NoiseRotation3D.None,
            NoiseCellularDistance distanceFunction = DefaultDistanceFunction,
            NoiseCellularReturn returnType = DefaultReturnType,
            float jitter = DefaultJitter)
        {
            NoiseType = SpecGuard.Defined(type, nameof(type));
            Frequency = SpecGuard.PositiveFinite(frequency, nameof(frequency));
            SeedOffset = seedOffset;
            Rotation3D = SpecGuard.Defined(rotation3D, nameof(rotation3D));
            DistanceFunction = SpecGuard.Defined(distanceFunction, nameof(distanceFunction));
            ReturnType = SpecGuard.Defined(returnType, nameof(returnType));
            Jitter = SpecGuard.NonNegativeFinite(jitter, nameof(jitter));
        }

        public static NoiseBasisSpec Default { get; } = new NoiseBasisSpec(NoiseType.OpenSimplex2);

        public NoiseType NoiseType { get; }

        public float Frequency { get; }

        public int SeedOffset { get; }

        public NoiseRotation3D Rotation3D { get; }

        public NoiseCellularDistance DistanceFunction { get; }

        public NoiseCellularReturn ReturnType { get; }

        public float Jitter { get; }

        public override NoiseNodeKind Kind => KindOf(NoiseType);

        public static NoiseNodeKind KindOf(NoiseType type)
        {
            switch (type)
            {
                case NoiseType.OpenSimplex2:
                    return NoiseNodeKind.OpenSimplex2;
                case NoiseType.Perlin:
                    return NoiseNodeKind.Perlin;
                case NoiseType.Cellular:
                    return NoiseNodeKind.Cellular;
                case NoiseType.Value:
                    return NoiseNodeKind.Value;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "unknown noise type");
            }
        }

        public static bool IsBasis(NoiseNodeKind kind)
        {
            return kind == NoiseNodeKind.OpenSimplex2 || kind == NoiseNodeKind.Perlin || kind == NoiseNodeKind.Cellular || kind == NoiseNodeKind.Value;
        }

        public static NoiseType TypeOf(NoiseNodeKind kind)
        {
            switch (kind)
            {
                case NoiseNodeKind.OpenSimplex2:
                    return NoiseType.OpenSimplex2;
                case NoiseNodeKind.Perlin:
                    return NoiseType.Perlin;
                case NoiseNodeKind.Cellular:
                    return NoiseType.Cellular;
                case NoiseNodeKind.Value:
                    return NoiseType.Value;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "is not a basis noise");
            }
        }
    }
}

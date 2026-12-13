using System;

namespace GameKit.Core
{
    public sealed class NoiseWarpSpec : NoiseNodeSpec
    {
        public const NoiseWarpType DefaultWarpType = NoiseWarpType.OpenSimplex2;
        public const float DefaultAmplitude = FastNoiseLite.DefaultDomainWarpAmplitude;
        public const float DefaultFrequency = FastNoiseLite.DefaultFrequency;
        public const int DefaultOctaves = FastNoiseLite.DefaultOctaves;
        public const float DefaultLacunarity = FastNoiseLite.DefaultLacunarity;
        public const float DefaultGain = FastNoiseLite.DefaultGain;

        public NoiseWarpSpec(
            NoiseNodeSpec source,
            NoiseWarpType warpType = DefaultWarpType,
            float amplitude = DefaultAmplitude,
            float frequency = DefaultFrequency,
            NoiseWarpFractalType fractal = NoiseWarpFractalType.None,
            int octaves = DefaultOctaves,
            float lacunarity = DefaultLacunarity,
            float gain = DefaultGain,
            int seedOffset = 0,
            NoiseRotation3D rotation3D = NoiseRotation3D.None)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            WarpType = SpecGuard.Defined(warpType, nameof(warpType));
            Amplitude = SpecGuard.Finite(amplitude, nameof(amplitude));
            Frequency = SpecGuard.PositiveFinite(frequency, nameof(frequency));
            Fractal = SpecGuard.Defined(fractal, nameof(fractal));
            Octaves = NoiseFractalSpec.Octave(octaves, nameof(octaves));
            Lacunarity = SpecGuard.Finite(lacunarity, nameof(lacunarity));
            Gain = SpecGuard.Finite(gain, nameof(gain));
            SeedOffset = seedOffset;
            Rotation3D = SpecGuard.Defined(rotation3D, nameof(rotation3D));
        }

        public NoiseNodeSpec Source { get; }

        public NoiseWarpType WarpType { get; }

        public float Amplitude { get; }

        public float Frequency { get; }

        public NoiseWarpFractalType Fractal { get; }

        public int Octaves { get; }

        public float Lacunarity { get; }

        public float Gain { get; }

        public int SeedOffset { get; }

        public NoiseRotation3D Rotation3D { get; }

        public override NoiseNodeKind Kind => NoiseNodeKind.DomainWarp;
    }
}

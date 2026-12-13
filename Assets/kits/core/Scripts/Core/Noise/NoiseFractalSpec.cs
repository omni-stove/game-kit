using System;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class NoiseFractalSpec : NoiseNodeSpec
    {
        public const int DefaultOctaves = FastNoiseLite.DefaultOctaves;
        public const float DefaultLacunarity = FastNoiseLite.DefaultLacunarity;
        public const float DefaultGain = FastNoiseLite.DefaultGain;
        public const float DefaultWeightedStrength = FastNoiseLite.DefaultWeightedStrength;
        public const float DefaultPingPongStrength = FastNoiseLite.DefaultPingPongStrength;

        // オクターブごとに元のノイズを 1 回引くので、書き間違えた大きな数で 1 点の計算が延々と続かないよう上限を置く。
        public const int MaxOctaves = 16;

        public NoiseFractalSpec(
            NoiseFractalType type,
            NoiseBasisSpec source,
            int octaves = DefaultOctaves,
            float lacunarity = DefaultLacunarity,
            float gain = DefaultGain,
            float weightedStrength = DefaultWeightedStrength,
            float pingPongStrength = DefaultPingPongStrength)
        {
            if (SpecGuard.Defined(type, nameof(type)) == NoiseFractalType.None)
            {
                throw new ArgumentOutOfRangeException(nameof(type), type, "type must be FBm, Ridged or PingPong");
            }

            FractalType = type;
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Octaves = Octave(octaves, nameof(octaves));
            Lacunarity = SpecGuard.Finite(lacunarity, nameof(lacunarity));
            Gain = SpecGuard.Finite(gain, nameof(gain));
            WeightedStrength = SpecGuard.Finite(weightedStrength, nameof(weightedStrength));
            PingPongStrength = SpecGuard.Finite(pingPongStrength, nameof(pingPongStrength));
        }

        public NoiseFractalType FractalType { get; }

        // FastNoiseLite のフラクタルはオクターブごとに元のノイズのシードと座標だけを変えるので、元のノイズの節しか受けない。
        public NoiseBasisSpec Source { get; }

        public int Octaves { get; }

        public float Lacunarity { get; }

        public float Gain { get; }

        public float WeightedStrength { get; }

        public float PingPongStrength { get; }

        public override NoiseNodeKind Kind => KindOf(FractalType);

        public static NoiseNodeKind KindOf(NoiseFractalType type)
        {
            switch (type)
            {
                case NoiseFractalType.FBm:
                    return NoiseNodeKind.FBm;
                case NoiseFractalType.Ridged:
                    return NoiseNodeKind.Ridged;
                case NoiseFractalType.PingPong:
                    return NoiseNodeKind.PingPong;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "is not a fractal");
            }
        }

        public static bool IsFractal(NoiseNodeKind kind)
        {
            return kind == NoiseNodeKind.FBm || kind == NoiseNodeKind.Ridged || kind == NoiseNodeKind.PingPong;
        }

        public static NoiseFractalType TypeOf(NoiseNodeKind kind)
        {
            switch (kind)
            {
                case NoiseNodeKind.FBm:
                    return NoiseFractalType.FBm;
                case NoiseNodeKind.Ridged:
                    return NoiseFractalType.Ridged;
                case NoiseNodeKind.PingPong:
                    return NoiseFractalType.PingPong;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "is not a fractal");
            }
        }

        internal static int Octave(int octaves, string paramName)
        {
            if (octaves < 1 || octaves > MaxOctaves)
            {
                throw new ArgumentOutOfRangeException(
                    paramName, octaves, paramName + " must be between 1 and " + MaxOctaves.ToString(CultureInfo.InvariantCulture));
            }

            return octaves;
        }
    }
}

using System;

namespace GameKit.Core
{
    public sealed class NoiseSpec
    {
        public const int DefaultSeed = FastNoiseLite.DefaultSeed;

        public NoiseSpec(int seed, NoiseNodeSpec root)
        {
            Seed = seed;
            Root = root ?? throw new ArgumentNullException(nameof(root));
        }

        public static NoiseSpec Default { get; } = new NoiseSpec(DefaultSeed, NoiseBasisSpec.Default);

        public int Seed { get; }

        public NoiseNodeSpec Root { get; }
    }
}

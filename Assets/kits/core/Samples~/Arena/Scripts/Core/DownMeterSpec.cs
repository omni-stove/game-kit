using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    public sealed class DownMeterSpec
    {
        public const float DefaultDownMax = 100f;
        public const float DefaultDecayPerSecond = 25f;
        public const float DefaultDownedSeconds = 1.5f;
        public const float DefaultGetUpInvulnerableSeconds = 1f;

        public static readonly DownMeterSpec Default = new DownMeterSpec();

        public DownMeterSpec(
            float downMax = DefaultDownMax,
            float decayPerSecond = DefaultDecayPerSecond,
            float downedSeconds = DefaultDownedSeconds,
            float getUpInvulnerableSeconds = DefaultGetUpInvulnerableSeconds)
        {
            DownMax = SpecGuard.PositiveFinite(downMax, nameof(downMax));
            DecayPerSecond = SpecGuard.NonNegativeFinite(decayPerSecond, nameof(decayPerSecond));
            DownedSeconds = SpecGuard.NonNegativeFinite(downedSeconds, nameof(downedSeconds));
            GetUpInvulnerableSeconds = SpecGuard.NonNegativeFinite(getUpInvulnerableSeconds, nameof(getUpInvulnerableSeconds));
        }

        public float DownMax { get; }

        public float DecayPerSecond { get; }

        public float DownedSeconds { get; }

        public float GetUpInvulnerableSeconds { get; }
    }
}

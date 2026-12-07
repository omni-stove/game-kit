using System;

namespace GameKit.Core
{
    public sealed class BreathTuning
    {
        public const float DefaultBreathSeconds = 15f;
        public const int DefaultDrownDamage = 10;
        public const float DefaultDrownIntervalSeconds = 1f;

        public static readonly BreathTuning Default = new BreathTuning();

        public BreathTuning(
            float breathSeconds = DefaultBreathSeconds,
            int drownDamage = DefaultDrownDamage,
            float drownIntervalSeconds = DefaultDrownIntervalSeconds)
        {
            SpecGuard.PositiveFinite(breathSeconds, nameof(breathSeconds));
            if (drownDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(drownDamage), drownDamage, "drownDamage must not be negative");
            }

            SpecGuard.PositiveFinite(drownIntervalSeconds, nameof(drownIntervalSeconds));
            BreathSeconds = breathSeconds;
            DrownDamage = drownDamage;
            DrownIntervalSeconds = drownIntervalSeconds;
        }

        public float BreathSeconds { get; }

        public int DrownDamage { get; }

        public float DrownIntervalSeconds { get; }
    }
}

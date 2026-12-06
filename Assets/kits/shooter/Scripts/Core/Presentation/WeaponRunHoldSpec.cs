using GameKit.Core;

namespace Shooter.Core
{
    public sealed class WeaponRunHoldSpec
    {
        public const float DefaultFullStrideMeters = 0.6f;
        public const float DefaultFullSwingSpeed = 5f;

        public static WeaponRunHoldSpec Default { get; } = new WeaponRunHoldSpec();

        public WeaponRunHoldSpec(float fullStrideMeters = DefaultFullStrideMeters, float fullSwingSpeed = DefaultFullSwingSpeed)
        {
            FullStrideMeters = SpecGuard.PositiveFinite(fullStrideMeters, nameof(fullStrideMeters));
            FullSwingSpeed = SpecGuard.PositiveFinite(fullSwingSpeed, nameof(fullSwingSpeed));
        }

        public float FullStrideMeters { get; }

        public float FullSwingSpeed { get; }
    }
}

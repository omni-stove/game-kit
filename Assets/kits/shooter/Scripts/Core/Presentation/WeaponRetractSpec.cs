using GameKit.Core;

namespace Shooter.Core
{
    public sealed class WeaponRetractSpec
    {
        public const float DefaultMaxRetractMeters = 0.25f;
        public const float DefaultMaxLowerDegrees = 50f;
        public const float DefaultWallMarginMeters = 0.05f;
        public const float DefaultBlendSeconds = 0.08f;

        public static WeaponRetractSpec Default { get; } = new WeaponRetractSpec();

        public WeaponRetractSpec(
            float maxRetractMeters = DefaultMaxRetractMeters,
            float maxLowerDegrees = DefaultMaxLowerDegrees,
            float wallMarginMeters = DefaultWallMarginMeters,
            float blendSeconds = DefaultBlendSeconds)
        {
            MaxRetractMeters = SpecGuard.NonNegativeFinite(maxRetractMeters, nameof(maxRetractMeters));
            MaxLowerDegrees = SpecGuard.Angle(maxLowerDegrees, nameof(maxLowerDegrees));
            WallMarginMeters = SpecGuard.NonNegativeFinite(wallMarginMeters, nameof(wallMarginMeters));
            BlendSeconds = SpecGuard.NonNegativeFinite(blendSeconds, nameof(blendSeconds));
        }

        public float MaxRetractMeters { get; }

        public float MaxLowerDegrees { get; }

        public float WallMarginMeters { get; }

        // 0 はその場で寄せ切る。
        public float BlendSeconds { get; }
    }
}

using GameKit.Core;

namespace Arena.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class BodyStats
    {
        public const int DefaultMaxHealth = 600;
        public const float DefaultWeight = 1f;
        public const float DefaultDownResistance = 1f;
        public const float DefaultWalkSpeed = 8f;
        public const int DefaultJumpCount = 2;
        public const float DefaultJumpPower = 10f;
        public const float DefaultAirDashSpeed = 16f;
        public const int DefaultAirDashCount = 1;
        public const float DefaultLandingLagSeconds = 0.3f;

        public static readonly BodyStats Default = new BodyStats();

        public BodyStats(
            int maxHealth = DefaultMaxHealth,
            float weight = DefaultWeight,
            float downResistance = DefaultDownResistance,
            float walkSpeed = DefaultWalkSpeed,
            int jumpCount = DefaultJumpCount,
            float jumpPower = DefaultJumpPower,
            float airDashSpeed = DefaultAirDashSpeed,
            int airDashCount = DefaultAirDashCount,
            float landingLagSeconds = DefaultLandingLagSeconds)
        {
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Weight = SpecGuard.PositiveFinite(weight, nameof(weight));

            // 受けたダウン値をこの値で割るので、0 を断る。
            DownResistance = SpecGuard.PositiveFinite(downResistance, nameof(downResistance));
            WalkSpeed = SpecGuard.NonNegativeFinite(walkSpeed, nameof(walkSpeed));
            JumpCount = SpecGuard.NonNegative(jumpCount, nameof(jumpCount));
            JumpPower = SpecGuard.NonNegativeFinite(jumpPower, nameof(jumpPower));
            AirDashSpeed = SpecGuard.NonNegativeFinite(airDashSpeed, nameof(airDashSpeed));
            AirDashCount = SpecGuard.NonNegative(airDashCount, nameof(airDashCount));
            LandingLagSeconds = SpecGuard.NonNegativeFinite(landingLagSeconds, nameof(landingLagSeconds));
        }

        public int MaxHealth { get; }

        public float Weight { get; }

        public float DownResistance { get; }

        public float WalkSpeed { get; }

        // 地上から跳んだ 1 回目を含めた、着地までに跳べる回数。
        public int JumpCount { get; }

        public float JumpPower { get; }

        public float AirDashSpeed { get; }

        public int AirDashCount { get; }

        public float LandingLagSeconds { get; }
    }
}

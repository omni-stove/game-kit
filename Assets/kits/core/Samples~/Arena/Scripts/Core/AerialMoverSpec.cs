using System;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class AerialMoverSpec
    {
        public const float DefaultGravity = 25f;
        public const float DefaultAirDashSeconds = 0.4f;
        public const float DefaultRadius = 0.5f;
        public const float DefaultHeight = 2f;
        public const float DefaultLockOnSeconds = 0.2f;
        public const float DefaultLockOnConeDegrees = 60f;
        public const float DefaultLockOnRange = 80f;

        public const string DefaultWalkSpeedStat = "walkSpeed";
        public const string DefaultJumpCountStat = "jumpCount";
        public const string DefaultJumpPowerStat = "jumpPower";
        public const string DefaultAirDashSpeedStat = "airDashSpeed";
        public const string DefaultAirDashCountStat = "airDashCount";
        public const string DefaultLandingLagSecondsStat = "landingLagSeconds";

        public static readonly LockOnSettings DefaultLockOn = new LockOnSettings(DefaultLockOnSeconds, DefaultLockOnConeDegrees, DefaultLockOnRange);

        public static readonly AerialMoverSpec Default = new AerialMoverSpec();

        public AerialMoverSpec(
            float gravity = DefaultGravity,
            float airDashSeconds = DefaultAirDashSeconds,
            float radius = DefaultRadius,
            float height = DefaultHeight,
            LockOnSettings lockOn = null,
            string walkSpeedStat = DefaultWalkSpeedStat,
            string jumpCountStat = DefaultJumpCountStat,
            string jumpPowerStat = DefaultJumpPowerStat,
            string airDashSpeedStat = DefaultAirDashSpeedStat,
            string airDashCountStat = DefaultAirDashCountStat,
            string landingLagSecondsStat = DefaultLandingLagSecondsStat)
        {
            Gravity = SpecGuard.PositiveFinite(gravity, nameof(gravity));
            AirDashSeconds = SpecGuard.NonNegativeFinite(airDashSeconds, nameof(airDashSeconds));
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            Height = SpecGuard.PositiveFinite(height, nameof(height));

            // 高さが直径より低いと、当たりの球が足元より下へはみ出して床に埋まる。
            if (height < radius * 2f)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be at least twice radius");
            }

            LockOn = lockOn ?? DefaultLockOn;
            WalkSpeedStat = SpecLists.Id(walkSpeedStat, nameof(walkSpeedStat));
            JumpCountStat = SpecLists.Id(jumpCountStat, nameof(jumpCountStat));
            JumpPowerStat = SpecLists.Id(jumpPowerStat, nameof(jumpPowerStat));
            AirDashSpeedStat = SpecLists.Id(airDashSpeedStat, nameof(airDashSpeedStat));
            AirDashCountStat = SpecLists.Id(airDashCountStat, nameof(airDashCountStat));
            LandingLagSecondsStat = SpecLists.Id(landingLagSecondsStat, nameof(landingLagSecondsStat));
        }

        public float Gravity { get; }

        public float AirDashSeconds { get; }

        public float Radius { get; }

        public float Height { get; }

        public LockOnSettings LockOn { get; }

        public string WalkSpeedStat { get; }

        public string JumpCountStat { get; }

        public string JumpPowerStat { get; }

        public string AirDashSpeedStat { get; }

        public string AirDashCountStat { get; }

        public string LandingLagSecondsStat { get; }
    }
}

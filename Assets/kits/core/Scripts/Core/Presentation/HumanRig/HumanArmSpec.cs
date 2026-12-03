namespace GameKit.Core
{
    public sealed class HumanArmSpec
    {
        public const float DefaultPalmMeters = 0.08f;
        public const float DefaultStartFlexDegrees = 45f;
        public const float DefaultForearmTwist = 0.6f;
        public const float DefaultFingerCurlDegrees = 40f;
        public const float DefaultMaxReach = 0.96f;

        public static HumanArmSpec Default { get; } = new HumanArmSpec();

        public HumanArmSpec(
            float palmMeters = DefaultPalmMeters,
            float startFlexDegrees = DefaultStartFlexDegrees,
            float forearmTwist = DefaultForearmTwist,
            float fingerCurlDegrees = DefaultFingerCurlDegrees,
            float maxReach = DefaultMaxReach)
        {
            PalmMeters = SpecGuard.NonNegativeFinite(palmMeters, nameof(palmMeters));

            // 曲げずに解くと肘の軸が定まらないので、0 は受け付けない。
            StartFlexDegrees = SpecGuard.PositiveAngle(startFlexDegrees, nameof(startFlexDegrees));
            ForearmTwist = SpecGuard.Fraction(forearmTwist, nameof(forearmTwist));
            FingerCurlDegrees = SpecGuard.Angle(fingerCurlDegrees, nameof(fingerCurlDegrees));
            SpecGuard.PositiveFinite(maxReach, nameof(maxReach));
            MaxReach = SpecGuard.Fraction(maxReach, nameof(maxReach));
        }

        public float PalmMeters { get; }

        public float StartFlexDegrees { get; }

        public float ForearmTwist { get; }

        public float FingerCurlDegrees { get; }

        public float MaxReach { get; }
    }
}

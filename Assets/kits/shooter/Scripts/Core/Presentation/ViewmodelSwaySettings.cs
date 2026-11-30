using System;

namespace Shooter.Core
{
    public sealed class ViewmodelSwaySettings
    {
        public const float DefaultBobHorizontalMeters = 0.028f;
        public const float DefaultBobVerticalMeters = 0.018f;

        // 左右 1 往復が 2 歩。全力疾走 (8 m/s) で毎秒 3 歩前後、歩き (5 m/s) で毎秒 2 歩前後になる人の歩調に合わせる。
        public const float DefaultBobCyclesPerMeter = 0.19f;
        public const float DefaultBobRollDegrees = 3.5f;
        public const float DefaultBobYawDegrees = 2f;
        public const float DefaultBobPitchDegrees = 1.5f;
        public const float DefaultBobReferenceSpeed = 5f;

        // 歩き (5 m/s) を 1 として、全力疾走 (8 m/s) で 1.6 倍まで大きく揺らす。
        public const float DefaultBobMaxScale = 1.6f;
        public const float DefaultBobSharpness = 8f;
        public const float DefaultLookLagSeconds = 0.02f;
        public const float DefaultMaxLookLagDegrees = 5f;
        public const float DefaultLookLagSharpness = 12f;
        public const float DefaultKickBackMeters = 0.03f;
        public const float DefaultKickPitchDegrees = 2f;
        public const float DefaultKickReturnPerSecond = 12f;
        public const float DefaultMaxKicks = 3f;
        public const float DefaultAdsSwayScale = 0.15f;
        public const float DefaultAdsKickScale = 0.4f;
        public const float DefaultMeleeWindupBackMeters = 0.06f;
        public const float DefaultMeleeThrustMeters = 0.2f;
        public const float DefaultMeleeSweepDegrees = 40f;
        public const float DefaultMeleeRollDegrees = 30f;
        public const float DefaultMeleeWindupFraction = 0.6f;

        public static readonly ViewmodelSwaySettings Default = new ViewmodelSwaySettings();

        public ViewmodelSwaySettings(
            float bobHorizontalMeters = DefaultBobHorizontalMeters,
            float bobVerticalMeters = DefaultBobVerticalMeters,
            float bobCyclesPerMeter = DefaultBobCyclesPerMeter,
            float bobRollDegrees = DefaultBobRollDegrees,
            float bobYawDegrees = DefaultBobYawDegrees,
            float bobPitchDegrees = DefaultBobPitchDegrees,
            float bobReferenceSpeed = DefaultBobReferenceSpeed,
            float bobMaxScale = DefaultBobMaxScale,
            float bobSharpness = DefaultBobSharpness,
            float lookLagSeconds = DefaultLookLagSeconds,
            float maxLookLagDegrees = DefaultMaxLookLagDegrees,
            float lookLagSharpness = DefaultLookLagSharpness,
            float kickBackMeters = DefaultKickBackMeters,
            float kickPitchDegrees = DefaultKickPitchDegrees,
            float kickReturnPerSecond = DefaultKickReturnPerSecond,
            float maxKicks = DefaultMaxKicks,
            float adsSwayScale = DefaultAdsSwayScale,
            float adsKickScale = DefaultAdsKickScale,
            float meleeWindupBackMeters = DefaultMeleeWindupBackMeters,
            float meleeThrustMeters = DefaultMeleeThrustMeters,
            float meleeSweepDegrees = DefaultMeleeSweepDegrees,
            float meleeRollDegrees = DefaultMeleeRollDegrees,
            float meleeWindupFraction = DefaultMeleeWindupFraction)
        {
            BobHorizontalMeters = NonNegative(bobHorizontalMeters, nameof(bobHorizontalMeters));
            BobVerticalMeters = NonNegative(bobVerticalMeters, nameof(bobVerticalMeters));
            BobCyclesPerMeter = NonNegative(bobCyclesPerMeter, nameof(bobCyclesPerMeter));
            BobRollDegrees = NonNegative(bobRollDegrees, nameof(bobRollDegrees));
            BobYawDegrees = NonNegative(bobYawDegrees, nameof(bobYawDegrees));
            BobPitchDegrees = NonNegative(bobPitchDegrees, nameof(bobPitchDegrees));
            BobReferenceSpeed = Positive(bobReferenceSpeed, nameof(bobReferenceSpeed));
            BobMaxScale = Positive(bobMaxScale, nameof(bobMaxScale));
            BobSharpness = Positive(bobSharpness, nameof(bobSharpness));
            LookLagSeconds = NonNegative(lookLagSeconds, nameof(lookLagSeconds));
            MaxLookLagDegrees = NonNegative(maxLookLagDegrees, nameof(maxLookLagDegrees));
            LookLagSharpness = Positive(lookLagSharpness, nameof(lookLagSharpness));
            KickBackMeters = NonNegative(kickBackMeters, nameof(kickBackMeters));
            KickPitchDegrees = NonNegative(kickPitchDegrees, nameof(kickPitchDegrees));
            KickReturnPerSecond = Positive(kickReturnPerSecond, nameof(kickReturnPerSecond));
            MaxKicks = NonNegative(maxKicks, nameof(maxKicks));
            AdsSwayScale = Fraction(adsSwayScale, nameof(adsSwayScale));
            AdsKickScale = Fraction(adsKickScale, nameof(adsKickScale));
            MeleeWindupBackMeters = NonNegative(meleeWindupBackMeters, nameof(meleeWindupBackMeters));
            MeleeThrustMeters = NonNegative(meleeThrustMeters, nameof(meleeThrustMeters));
            MeleeSweepDegrees = NonNegative(meleeSweepDegrees, nameof(meleeSweepDegrees));
            MeleeRollDegrees = NonNegative(meleeRollDegrees, nameof(meleeRollDegrees));
            MeleeWindupFraction = Fraction(meleeWindupFraction, nameof(meleeWindupFraction));
        }

        public float BobHorizontalMeters { get; }

        public float BobVerticalMeters { get; }

        public float BobCyclesPerMeter { get; }

        public float BobRollDegrees { get; }

        public float BobYawDegrees { get; }

        public float BobPitchDegrees { get; }

        public float BobReferenceSpeed { get; }

        public float BobMaxScale { get; }

        public float BobSharpness { get; }

        public float LookLagSeconds { get; }

        public float MaxLookLagDegrees { get; }

        public float LookLagSharpness { get; }

        public float KickBackMeters { get; }

        public float KickPitchDegrees { get; }

        public float KickReturnPerSecond { get; }

        // 連射で跳ね上がりが積み上がり、銃が画面の外へ出ないよう重ねる発数に上限を置く。
        public float MaxKicks { get; }

        public float AdsSwayScale { get; }

        public float AdsKickScale { get; }

        public float MeleeWindupBackMeters { get; }

        public float MeleeThrustMeters { get; }

        public float MeleeSweepDegrees { get; }

        public float MeleeRollDegrees { get; }

        public float MeleeWindupFraction { get; }

        private static float NonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, $"{name} must be a non-negative finite number");
            }

            return value;
        }

        private static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, $"{name} must be a positive finite number");
            }

            return value;
        }

        private static float Fraction(float value, string name)
        {
            if (!(value >= 0f) || value > 1f)
            {
                throw new ArgumentOutOfRangeException(name, value, $"{name} must be within [0, 1]");
            }

            return value;
        }
    }
}

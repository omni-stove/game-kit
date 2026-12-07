using System.Collections.Generic;
using GameKit.Core;

namespace RailShooter.Core
{
    public static class SpecJson
    {
        public const string ResourcePath = "RailShooter/tuning";

        public const string AreaHalfWidthItem = "areaHalfWidth";
        public const string AreaHalfHeightItem = "areaHalfHeight";
        public const string MoveSpeedItem = "moveSpeed";
        public const string AimDistanceItem = "aimDistance";
        public const string AimHalfWidthItem = "aimHalfWidth";
        public const string AimHalfHeightItem = "aimHalfHeight";
        public const string AimSpeedItem = "aimSpeed";
        public const string HealthItem = "health";
        public const string HitRadiusItem = "hitRadius";
        public const string ShotSpeedItem = "shotSpeed";
        public const string ShotIntervalItem = "shotInterval";
        public const string ShotDamageItem = "shotDamage";
        public const string ShotRadiusItem = "shotRadius";
        public const string ShotRangeItem = "shotRange";
        public const string LockOnLimitItem = "lockOnLimit";
        public const string LockOnDelayItem = "lockOnDelay";
        public const string LockOnRadiusItem = "lockOnRadius";
        public const string LockOnRangeItem = "lockOnRange";
        public const string HomingSpeedItem = "homingSpeed";
        public const string HomingDamageItem = "homingDamage";
        public const string HomingRadiusItem = "homingRadius";
        public const string HomingSecondsItem = "homingSeconds";
        public const string RollSecondsItem = "rollSeconds";
        public const string RollCooldownSecondsItem = "rollCooldownSeconds";
        public const string GaugeMaxItem = "gaugeMax";
        public const string GaugeDrainPerSecondItem = "gaugeDrainPerSecond";
        public const string GaugeRefillPerSecondItem = "gaugeRefillPerSecond";
        public const string GaugeRecoverItem = "gaugeRecover";
        public const string BoostScaleItem = "boostScale";
        public const string BrakeScaleItem = "brakeScale";
        public const string RingRadiusItem = "ringRadius";
        public const string RingHealItem = "ringHeal";
        public const string ChainBonusItem = "chainBonus";
        public const string AccuracyBonusItem = "accuracyBonus";

        private const string _kind = "railshooter tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            AreaHalfWidthItem,
            AreaHalfHeightItem,
            MoveSpeedItem,
            AimDistanceItem,
            AimHalfWidthItem,
            AimHalfHeightItem,
            AimSpeedItem,
            HealthItem,
            HitRadiusItem,
            ShotSpeedItem,
            ShotIntervalItem,
            ShotDamageItem,
            ShotRadiusItem,
            ShotRangeItem,
            LockOnLimitItem,
            LockOnDelayItem,
            LockOnRadiusItem,
            LockOnRangeItem,
            HomingSpeedItem,
            HomingDamageItem,
            HomingRadiusItem,
            HomingSecondsItem,
            RollSecondsItem,
            RollCooldownSecondsItem,
            GaugeMaxItem,
            GaugeDrainPerSecondItem,
            GaugeRefillPerSecondItem,
            GaugeRecoverItem,
            BoostScaleItem,
            BrakeScaleItem,
            RingRadiusItem,
            RingHealItem,
            ChainBonusItem,
            AccuracyBonusItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                fields.ReadFloat(AreaHalfWidthItem, Spec.DefaultAreaHalfWidth),
                fields.ReadFloat(AreaHalfHeightItem, Spec.DefaultAreaHalfHeight),
                fields.ReadFloat(MoveSpeedItem, Spec.DefaultMoveSpeed),
                fields.ReadFloat(AimDistanceItem, Spec.DefaultAimDistance),
                fields.ReadFloat(AimHalfWidthItem, Spec.DefaultAimHalfWidth),
                fields.ReadFloat(AimHalfHeightItem, Spec.DefaultAimHalfHeight),
                fields.ReadFloat(AimSpeedItem, Spec.DefaultAimSpeed),
                fields.ReadInt(HealthItem, Spec.DefaultHealth),
                fields.ReadFloat(HitRadiusItem, Spec.DefaultHitRadius),
                fields.ReadFloat(ShotSpeedItem, Spec.DefaultShotSpeed),
                fields.ReadFloat(ShotIntervalItem, Spec.DefaultShotInterval),
                fields.ReadInt(ShotDamageItem, Spec.DefaultShotDamage),
                fields.ReadFloat(ShotRadiusItem, Spec.DefaultShotRadius),
                fields.ReadFloat(ShotRangeItem, Spec.DefaultShotRange),
                fields.ReadInt(LockOnLimitItem, Spec.DefaultLockOnLimit),
                fields.ReadFloat(LockOnDelayItem, Spec.DefaultLockOnDelay),
                fields.ReadFloat(LockOnRadiusItem, Spec.DefaultLockOnRadius),
                fields.ReadFloat(LockOnRangeItem, Spec.DefaultLockOnRange),
                fields.ReadFloat(HomingSpeedItem, Spec.DefaultHomingSpeed),
                fields.ReadInt(HomingDamageItem, Spec.DefaultHomingDamage),
                fields.ReadFloat(HomingRadiusItem, Spec.DefaultHomingRadius),
                fields.ReadFloat(HomingSecondsItem, Spec.DefaultHomingSeconds),
                fields.ReadFloat(RollSecondsItem, Spec.DefaultRollSeconds),
                fields.ReadFloat(RollCooldownSecondsItem, Spec.DefaultRollCooldownSeconds),
                fields.ReadFloat(GaugeMaxItem, Spec.DefaultGaugeMax),
                fields.ReadFloat(GaugeDrainPerSecondItem, Spec.DefaultGaugeDrainPerSecond),
                fields.ReadFloat(GaugeRefillPerSecondItem, Spec.DefaultGaugeRefillPerSecond),
                fields.ReadFloat(GaugeRecoverItem, Spec.DefaultGaugeRecover),
                fields.ReadFloat(BoostScaleItem, Spec.DefaultBoostScale),
                fields.ReadFloat(BrakeScaleItem, Spec.DefaultBrakeScale),
                fields.ReadFloat(RingRadiusItem, Spec.DefaultRingRadius),
                fields.ReadInt(RingHealItem, Spec.DefaultRingHeal),
                fields.ReadInt(ChainBonusItem, Spec.DefaultChainBonus),
                fields.ReadInt(AccuracyBonusItem, Spec.DefaultAccuracyBonus))));
        }
    }
}

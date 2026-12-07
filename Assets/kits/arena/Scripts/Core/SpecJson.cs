using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    public static class SpecJson
    {
        public const string GravityItem = "gravity";
        public const string LockOnItem = "lockOn";
        public const string CameraDistanceItem = "cameraDistance";
        public const string CameraHeightItem = "cameraHeight";
        public const string DownMaxItem = "downMax";
        public const string DownDecayPerSecondItem = "downDecayPerSecond";
        public const string DownedSecondsItem = "downedSeconds";
        public const string GetUpInvulnerableSecondsItem = "getUpInvulnerableSeconds";
        public const string TimeLimitSecondsItem = "timeLimitSeconds";
        public const string BaseStatsItem = "baseStats";
        public const string RobotRadiusItem = "robotRadius";
        public const string RobotHeightItem = "robotHeight";
        public const string AirDashSecondsItem = "airDashSeconds";
        public const string CameraFitMarginItem = "cameraFitMargin";
        public const string FriendlyFireItem = "friendlyFire";

        private const string _kind = "arena tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            GravityItem,
            LockOnItem,
            CameraDistanceItem,
            CameraHeightItem,
            DownMaxItem,
            DownDecayPerSecondItem,
            DownedSecondsItem,
            GetUpInvulnerableSecondsItem,
            TimeLimitSecondsItem,
            BaseStatsItem,
            RobotRadiusItem,
            RobotHeightItem,
            AirDashSecondsItem,
            CameraFitMarginItem,
            HealthBarJson.Item,
            FriendlyFireItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var lockOn = JsonParts.ReadLockOn(fields, LockOnItem, Spec.DefaultLockOn);
                var baseStats = JsonParts.ReadBodyStats(fields, BaseStatsItem, BodyStats.Default);
                var healthBar = HealthBarJson.Read(fields, Spec.DefaultHealthBar);
                return SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadFloat(GravityItem, Spec.DefaultGravity),
                    lockOn,
                    fields.ReadFloat(CameraDistanceItem, Spec.DefaultCameraDistance),
                    fields.ReadFloat(CameraHeightItem, Spec.DefaultCameraHeight),
                    fields.ReadFloat(DownMaxItem, Spec.DefaultDownMax),
                    fields.ReadFloat(DownDecayPerSecondItem, Spec.DefaultDownDecayPerSecond),
                    fields.ReadFloat(DownedSecondsItem, Spec.DefaultDownedSeconds),
                    fields.ReadFloat(GetUpInvulnerableSecondsItem, Spec.DefaultGetUpInvulnerableSeconds),
                    fields.ReadFloat(TimeLimitSecondsItem, Spec.DefaultTimeLimitSeconds),
                    baseStats,
                    fields.ReadFloat(RobotRadiusItem, Spec.DefaultRobotRadius),
                    fields.ReadFloat(RobotHeightItem, Spec.DefaultRobotHeight),
                    fields.ReadFloat(AirDashSecondsItem, Spec.DefaultAirDashSeconds),
                    fields.ReadFloat(CameraFitMarginItem, Spec.DefaultCameraFitMargin),
                    healthBar,
                    fields.ReadEnum(FriendlyFireItem, Spec.DefaultFriendlyFire)));
            });
        }
    }
}

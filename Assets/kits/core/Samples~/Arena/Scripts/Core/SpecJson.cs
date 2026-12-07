using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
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

        public const string LockOnSecondsItem = "lockOnSeconds";
        public const string ConeDegreesItem = "coneDegrees";
        public const string RangeItem = "range";

        private const string _kind = "arena tuning JSON";

        public static IReadOnlyList<string> LockOnItemNames { get; } = new[] { LockOnSecondsItem, ConeDegreesItem, RangeItem };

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
                var lockOn = ReadLockOn(fields, LockOnItem, Spec.DefaultLockOn);
                var baseStats = StatSheetJson.Read(fields, BaseStatsItem, ArenaStats.DefaultBaseStats);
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

        // 書かなかった項目は fallback の値を使う。円錐の角度だけを変えるのに、全部を書き写さずに済むようにするため。
        // core の AerialMoverJson で読まないのは、tuning.json がロックオンを aerialMover の囲みの外の lockOn に書くため。
        private static LockOnSettings ReadLockOn(ServerDataJson.Fields parent, string name, LockOnSettings fallback)
        {
            var fields = parent.Object(name, LockOnItemNames);
            if (fields == null)
            {
                return fallback;
            }

            var seconds = fields.ReadFloat(LockOnSecondsItem, fallback.LockOnSeconds);
            var cone = fields.ReadFloat(ConeDegreesItem, fallback.ConeDegrees);
            var range = fields.ReadFloat(RangeItem, fallback.Range);
            return SpecJsonReader.Build(fields, LockOnItemNames, () => new LockOnSettings(seconds, cone, range));
        }
    }
}

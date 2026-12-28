using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 単独の JSON として読むほか、各ゲームの調整値の JSON に "aerialMover": { ... } として埋めて読める。
    public static class AerialMoverJson
    {
        public const string ResourcePath = "Tuning/aerial-mover";

        public const string Item = "aerialMover";

        public const string GravityItem = "gravity";
        public const string AirDashSecondsItem = "airDashSeconds";
        public const string RadiusItem = "radius";
        public const string HeightItem = "height";
        public const string LockOnItem = "lockOn";
        public const string WalkSpeedStatItem = "walkSpeedStat";
        public const string JumpCountStatItem = "jumpCountStat";
        public const string JumpPowerStatItem = "jumpPowerStat";
        public const string AirDashSpeedStatItem = "airDashSpeedStat";
        public const string AirDashCountStatItem = "airDashCountStat";
        public const string LandingLagSecondsStatItem = "landingLagSecondsStat";

        public const string LockOnSecondsItem = "lockOnSeconds";
        public const string ConeDegreesItem = "coneDegrees";
        public const string RangeItem = "range";

        private const string _kind = "aerial mover JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            GravityItem,
            AirDashSecondsItem,
            RadiusItem,
            HeightItem,
            LockOnItem,
            WalkSpeedStatItem,
            JumpCountStatItem,
            JumpPowerStatItem,
            AirDashSpeedStatItem,
            AirDashCountStatItem,
            LandingLagSecondsStatItem,
        };

        public static IReadOnlyList<string> LockOnItemNames { get; } = new[] { LockOnSecondsItem, ConeDegreesItem, RangeItem };

        public static AerialMoverSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => ReadSpec(fields, AerialMoverSpec.Default));
        }

        // fields に aerialMover の囲みが無ければ fallback をそのまま返す。
        public static AerialMoverSpec Read(ServerDataJson.Fields fields, AerialMoverSpec fallback)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            var mover = fields.Object(Item, ItemNames);
            return mover == null ? fallback : ReadSpec(mover, fallback);
        }

        private static AerialMoverSpec ReadSpec(ServerDataJson.Fields fields, AerialMoverSpec fallback)
        {
            var gravity = fields.ReadFloat(GravityItem, fallback.Gravity);
            var airDashSeconds = fields.ReadFloat(AirDashSecondsItem, fallback.AirDashSeconds);
            var radius = fields.ReadFloat(RadiusItem, fallback.Radius);
            var height = fields.ReadFloat(HeightItem, fallback.Height);
            var lockOn = ReadLockOn(fields, fallback.LockOn);
            var walkSpeedStat = fields.ReadString(WalkSpeedStatItem, fallback.WalkSpeedStat);
            var jumpCountStat = fields.ReadString(JumpCountStatItem, fallback.JumpCountStat);
            var jumpPowerStat = fields.ReadString(JumpPowerStatItem, fallback.JumpPowerStat);
            var airDashSpeedStat = fields.ReadString(AirDashSpeedStatItem, fallback.AirDashSpeedStat);
            var airDashCountStat = fields.ReadString(AirDashCountStatItem, fallback.AirDashCountStat);
            var landingLagSecondsStat = fields.ReadString(LandingLagSecondsStatItem, fallback.LandingLagSecondsStat);
            return SpecJsonReader.Build(fields, ItemNames, () => new AerialMoverSpec(
                gravity,
                airDashSeconds,
                radius,
                height,
                lockOn,
                walkSpeedStat,
                jumpCountStat,
                jumpPowerStat,
                airDashSpeedStat,
                airDashCountStat,
                landingLagSecondsStat));
        }

        // 書かなかった項目は fallback の値を使う。円錐の角度だけを変えるのに、全部を書き写さずに済むようにするため。
        private static LockOnSettings ReadLockOn(ServerDataJson.Fields parent, LockOnSettings fallback)
        {
            var fields = parent.Object(LockOnItem, LockOnItemNames);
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

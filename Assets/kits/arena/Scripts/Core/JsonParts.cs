using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // tuning と parts の JSON が共に使う欄の読み方。撃ち方は core の ShotPatternJson で読む。
    // ロックオンを core の AerialMoverJson で読まないのは、tuning.json がロックオンを aerialMover の囲みの外の lockOn に書くため。
    public static class JsonParts
    {
        public const string LockOnSecondsItem = "lockOnSeconds";
        public const string ConeDegreesItem = "coneDegrees";
        public const string RangeItem = "range";

        public const string MaxHealthItem = "maxHealth";
        public const string WeightItem = "weight";
        public const string DownResistanceItem = "downResistance";
        public const string WalkSpeedItem = "walkSpeed";
        public const string JumpCountItem = "jumpCount";
        public const string JumpPowerItem = "jumpPower";
        public const string AirDashSpeedItem = "airDashSpeed";
        public const string AirDashCountItem = "airDashCount";
        public const string LandingLagSecondsItem = "landingLagSeconds";

        public static IReadOnlyList<string> LockOnItemNames { get; } = new[] { LockOnSecondsItem, ConeDegreesItem, RangeItem };

        public static IReadOnlyList<string> FrameStatItemNames { get; } = new[] { MaxHealthItem, WeightItem, DownResistanceItem };

        public static IReadOnlyList<string> LegsStatItemNames { get; } = new[]
        {
            WalkSpeedItem, JumpCountItem, JumpPowerItem, AirDashSpeedItem, AirDashCountItem, LandingLagSecondsItem,
        };

        public static IReadOnlyList<string> StatItemNames { get; } = new[]
        {
            MaxHealthItem, WeightItem, DownResistanceItem, WalkSpeedItem, JumpCountItem, JumpPowerItem, AirDashSpeedItem, AirDashCountItem, LandingLagSecondsItem,
        };

        // 書かなかった項目は fallback の値を使う。円錐の角度だけを変えるのに、全部を書き写さずに済むようにするため。
        public static LockOnSettings ReadLockOn(ServerDataJson.Fields parent, string name, LockOnSettings fallback)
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

        public static BodyStats ReadBodyStats(ServerDataJson.Fields parent, string name, BodyStats fallback)
        {
            var fields = parent.Object(name, StatItemNames);
            if (fields == null)
            {
                return fallback;
            }

            var maxHealth = fields.ReadInt(MaxHealthItem, fallback.MaxHealth);
            var weight = fields.ReadFloat(WeightItem, fallback.Weight);
            var downResistance = fields.ReadFloat(DownResistanceItem, fallback.DownResistance);
            var walkSpeed = fields.ReadFloat(WalkSpeedItem, fallback.WalkSpeed);
            var jumpCount = fields.ReadInt(JumpCountItem, fallback.JumpCount);
            var jumpPower = fields.ReadFloat(JumpPowerItem, fallback.JumpPower);
            var airDashSpeed = fields.ReadFloat(AirDashSpeedItem, fallback.AirDashSpeed);
            var airDashCount = fields.ReadInt(AirDashCountItem, fallback.AirDashCount);
            var landingLag = fields.ReadFloat(LandingLagSecondsItem, fallback.LandingLagSeconds);
            return SpecJsonReader.Build(fields, StatItemNames, () => new BodyStats(
                maxHealth, weight, downResistance, walkSpeed, jumpCount, jumpPower, airDashSpeed, airDashCount, landingLag));
        }

        // 補正はスロットが読む能力の項目だけを受け付ける。フレームに脚の項目を書いたら、知らない項目として場所付きで断る。
        public static StatModifiers ReadModifiers(ServerDataJson.Fields parent, string name, IReadOnlyList<string> known)
        {
            var fields = parent.Object(name, known);
            if (fields == null)
            {
                return StatModifiers.None;
            }

            var maxHealth = fields.ReadInt(MaxHealthItem, 0);
            var weight = fields.ReadFloat(WeightItem, 0f);
            var downResistance = fields.ReadFloat(DownResistanceItem, 0f);
            var walkSpeed = fields.ReadFloat(WalkSpeedItem, 0f);
            var jumpCount = fields.ReadInt(JumpCountItem, 0);
            var jumpPower = fields.ReadFloat(JumpPowerItem, 0f);
            var airDashSpeed = fields.ReadFloat(AirDashSpeedItem, 0f);
            var airDashCount = fields.ReadInt(AirDashCountItem, 0);
            var landingLag = fields.ReadFloat(LandingLagSecondsItem, 0f);
            return SpecJsonReader.Build(fields, known, () => new StatModifiers(
                maxHealth, weight, downResistance, walkSpeed, jumpCount, jumpPower, airDashSpeed, airDashCount, landingLag));
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // tuning と parts の JSON が共に使う欄の読み方。core にロックオンと撃ち方を JSON から読む型が無いので、ここで持つ。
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

        public const string KindItem = "kind";
        public const string CountItem = "count";
        public const string SpreadItem = "spread";
        public const string SpeedItem = "speed";
        public const string TurnRateItem = "turnRate";
        public const string GravityItem = "gravity";
        public const string DelayItem = "delay";
        public const string LifetimeItem = "lifetime";
        public const string DamageItem = "damage";
        public const string DownPowerItem = "downPower";
        public const string CooldownItem = "cooldown";
        public const string RadiusItem = "radius";
        public const string BurstRadiusItem = "burstRadius";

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

        public static IReadOnlyList<string> ShotItemNames { get; } = new[]
        {
            KindItem, CountItem, SpreadItem, SpeedItem, TurnRateItem, GravityItem, DelayItem, LifetimeItem, DamageItem, DownPowerItem, CooldownItem, RadiusItem, BurstRadiusItem,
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

        // kind は書かせる。書き忘れた撃ち方を既定の種類で黙って飛ばさないため。
        public static ShotPatternSpec ReadShot(ServerDataJson.Fields parent, string name)
        {
            var fields = parent.Object(name, ShotItemNames);
            if (fields == null)
            {
                return null;
            }

            var kindPath = fields.ItemPath(KindItem);
            var kind = ShotKinds.FromName(fields.ToName(kindPath, fields.Require(KindItem), ShotKinds.Names));
            var count = fields.ReadInt(CountItem, ShotPatternSpec.DefaultCount);
            var spread = fields.ReadFloat(SpreadItem, ShotPatternSpec.DefaultSpread);
            var speed = fields.ReadFloat(SpeedItem, ShotPatternSpec.DefaultSpeed);
            var turnRate = fields.ReadFloat(TurnRateItem, ShotPatternSpec.DefaultTurnRate);
            var gravity = fields.ReadFloat(GravityItem, ShotPatternSpec.DefaultGravity);
            var delay = fields.ReadFloat(DelayItem, ShotPatternSpec.DefaultDelay);
            var lifetime = fields.ReadFloat(LifetimeItem, ShotPatternSpec.DefaultLifetime);
            var damage = fields.ReadInt(DamageItem, ShotPatternSpec.DefaultDamage);
            var downPower = fields.ReadFloat(DownPowerItem, ShotPatternSpec.DefaultDownPower);
            var cooldown = fields.ReadFloat(CooldownItem, ShotPatternSpec.DefaultCooldown);
            var radius = fields.ReadFloat(RadiusItem, ShotPatternSpec.DefaultRadius);
            var burstRadius = fields.ReadFloat(BurstRadiusItem, ShotPatternSpec.DefaultBurstRadius);
            return SpecJsonReader.Build(fields, ShotItemNames, () => new ShotPatternSpec(
                kind, count, spread, speed, turnRate, gravity, delay, lifetime, damage, downPower, cooldown, radius, burstRadius));
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class ShotPatternJson
    {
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
        public const string VerticalTurnRateItem = "verticalTurnRate";
        public const string BurstItem = "burst";
        public const string BurstIntervalItem = "burstInterval";
        public const string YawItem = "yaw";
        public const string PitchItem = "pitch";
        public const string LingerItem = "linger";
        public const string StunItem = "stun";
        public const string KnockItem = "knock";
        public const string ThenItem = "then";

        // JSON の数は無限大を書けないので、毎刻み目標へ向き直る誘導はこの綴りで書かせる。
        public const string InfiniteTurnRate = "infinite";

        private const string _kind = "shot pattern JSON";

        private static readonly string[] _turnRateNames = { InfiniteTurnRate };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            KindItem, CountItem, SpreadItem, SpeedItem, TurnRateItem, GravityItem, DelayItem, LifetimeItem, DamageItem, DownPowerItem, CooldownItem, RadiusItem, BurstRadiusItem,
            VerticalTurnRateItem, BurstItem, BurstIntervalItem, YawItem, PitchItem, LingerItem, StunItem, KnockItem, ThenItem,
        };

        // 続く段は撃ち出したあとの飛び方だけを持つので、撃ち出し方 (数・広がり・溜め・間隔・連射・向き) を書かせない。書いても効かない値を黙って通さないため。
        public static IReadOnlyList<string> StageItemNames { get; } = new[]
        {
            KindItem, SpeedItem, TurnRateItem, VerticalTurnRateItem, GravityItem, LifetimeItem, DamageItem, DownPowerItem, RadiusItem, BurstRadiusItem,
            LingerItem, StunItem, KnockItem, ThenItem,
        };

        public static ShotPatternSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, ReadFields);
        }

        // 書かなければ null を返すのは、撃たない装備品や部品に撃ち方の欄を書かせないため。
        public static ShotPatternSpec Read(ServerDataJson.Fields parent, string name)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var fields = parent.Object(name, ItemNames);
            return fields == null ? null : ReadFields(fields);
        }

        public static ShotPatternPart ReadPart(ServerDataJson.Fields parent, string name)
        {
            var shot = Read(parent, name);
            return shot == null ? null : new ShotPatternPart(shot);
        }

        // kind は書かせる。書き忘れた撃ち方を既定の種類で黙って飛ばさないため。
        public static ShotPatternSpec ReadFields(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var kind = ReadKind(fields);
            var count = fields.ReadInt(CountItem, ShotPatternSpec.DefaultCount);
            var spread = fields.ReadFloat(SpreadItem, ShotPatternSpec.DefaultSpread);
            var speed = fields.ReadFloat(SpeedItem, ShotPatternSpec.DefaultSpeed);
            var turnRate = ReadTurnRate(fields, TurnRateItem) ?? ShotPatternSpec.DefaultTurnRate;
            var verticalTurnRate = ReadTurnRate(fields, VerticalTurnRateItem);
            var gravity = fields.ReadFloat(GravityItem, ShotPatternSpec.DefaultGravity);
            var delay = fields.ReadFloat(DelayItem, ShotPatternSpec.DefaultDelay);
            var lifetime = fields.ReadFloat(LifetimeItem, ShotPatternSpec.DefaultLifetime);
            var damage = fields.ReadInt(DamageItem, ShotPatternSpec.DefaultDamage);
            var downPower = fields.ReadFloat(DownPowerItem, ShotPatternSpec.DefaultDownPower);
            var cooldown = fields.ReadFloat(CooldownItem, ShotPatternSpec.DefaultCooldown);
            var radius = fields.ReadFloat(RadiusItem, ShotPatternSpec.DefaultRadius);
            var burstRadius = fields.ReadFloat(BurstRadiusItem, ShotPatternSpec.DefaultBurstRadius);
            var burst = fields.ReadInt(BurstItem, ShotPatternSpec.DefaultBurst);
            var burstInterval = fields.ReadFloat(BurstIntervalItem, ShotPatternSpec.DefaultBurstInterval);
            var yaw = fields.ReadFloat(YawItem, ShotPatternSpec.DefaultYaw);
            var pitch = fields.ReadFloat(PitchItem, ShotPatternSpec.DefaultPitch);
            var linger = fields.ReadFloat(LingerItem, ShotPatternSpec.DefaultLinger);
            var stun = fields.ReadFloat(StunItem, ShotPatternSpec.DefaultStun);
            var knock = fields.ReadFloat(KnockItem, ShotPatternSpec.DefaultKnock);
            var then = ReadStage(fields);
            return SpecJsonReader.Build(fields, ItemNames, () => new ShotPatternSpec(
                kind, count, spread, speed, turnRate, gravity, delay, lifetime, damage, downPower, cooldown, radius, burstRadius,
                verticalTurnRate, burst, burstInterval, yaw, pitch, linger, stun, knock, then));
        }

        private static ShotPatternSpec ReadStage(ServerDataJson.Fields parent)
        {
            var fields = parent.Object(ThenItem, StageItemNames);
            if (fields == null)
            {
                return null;
            }

            var kind = ReadKind(fields);
            var speed = fields.ReadFloat(SpeedItem, ShotPatternSpec.DefaultSpeed);
            var turnRate = ReadTurnRate(fields, TurnRateItem) ?? ShotPatternSpec.DefaultTurnRate;
            var verticalTurnRate = ReadTurnRate(fields, VerticalTurnRateItem);
            var gravity = fields.ReadFloat(GravityItem, ShotPatternSpec.DefaultGravity);
            var lifetime = fields.ReadFloat(LifetimeItem, ShotPatternSpec.DefaultLifetime);
            var damage = fields.ReadInt(DamageItem, ShotPatternSpec.DefaultDamage);
            var downPower = fields.ReadFloat(DownPowerItem, ShotPatternSpec.DefaultDownPower);
            var radius = fields.ReadFloat(RadiusItem, ShotPatternSpec.DefaultRadius);
            var burstRadius = fields.ReadFloat(BurstRadiusItem, ShotPatternSpec.DefaultBurstRadius);
            var linger = fields.ReadFloat(LingerItem, ShotPatternSpec.DefaultLinger);
            var stun = fields.ReadFloat(StunItem, ShotPatternSpec.DefaultStun);
            var knock = fields.ReadFloat(KnockItem, ShotPatternSpec.DefaultKnock);
            var then = ReadStage(fields);
            return SpecJsonReader.Build(fields, StageItemNames, () => new ShotPatternSpec(
                kind,
                speed: speed,
                turnRate: turnRate,
                gravity: gravity,
                lifetime: lifetime,
                damage: damage,
                downPower: downPower,
                radius: radius,
                burstRadius: burstRadius,
                verticalTurnRate: verticalTurnRate,
                linger: linger,
                stun: stun,
                knock: knock,
                then: then));
        }

        private static ShotKind ReadKind(ServerDataJson.Fields fields)
        {
            return ShotKinds.FromName(fields.ToName(fields.ItemPath(KindItem), fields.Require(KindItem), ShotKinds.Names));
        }

        private static float? ReadTurnRate(ServerDataJson.Fields fields, string name)
        {
            var node = fields.Find(name);
            if (node == null)
            {
                return null;
            }

            var path = fields.ItemPath(name);
            if (node.Kind == JsonNodeKind.String)
            {
                _ = fields.ToName(path, node, _turnRateNames);
                return float.PositiveInfinity;
            }

            // 大きすぎる数を無限大として通さないのは、環境によって無限大になったり断られたりして、同じ JSON の飛び方が揃わないため。
            var value = fields.ToFloat(path, node);
            if (float.IsInfinity(value))
            {
                throw fields.Invalid(path, node, "is too large; write \"" + InfiniteTurnRate + "\" to turn straight to the target each step");
            }

            return value;
        }
    }
}

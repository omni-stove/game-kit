using System;

namespace GameKit.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class ShotPatternSpec
    {
        public const int DefaultCount = 1;
        public const float DefaultSpread = 0f;
        public const float DefaultSpeed = 30f;
        public const float DefaultTurnRate = 0f;
        public const float DefaultGravity = 0f;
        public const float DefaultDelay = 0f;
        public const float DefaultLifetime = 2f;
        public const int DefaultDamage = 20;
        public const float DefaultDownPower = 10f;
        public const float DefaultCooldown = 1f;
        public const float DefaultRadius = 0.3f;
        public const float DefaultBurstRadius = 2f;
        public const int DefaultBurst = 1;
        public const float DefaultBurstInterval = 0f;
        public const float DefaultYaw = 0f;
        public const float DefaultPitch = 0f;
        public const float DefaultLinger = 0f;
        public const float DefaultStun = 0f;
        public const float DefaultKnock = 0f;

        public ShotPatternSpec(
            ShotKind kind,
            int count = DefaultCount,
            float spread = DefaultSpread,
            float speed = DefaultSpeed,
            float turnRate = DefaultTurnRate,
            float gravity = DefaultGravity,
            float delay = DefaultDelay,
            float lifetime = DefaultLifetime,
            int damage = DefaultDamage,
            float downPower = DefaultDownPower,
            float cooldown = DefaultCooldown,
            float radius = DefaultRadius,
            float burstRadius = DefaultBurstRadius,
            float? verticalTurnRate = null,
            int burst = DefaultBurst,
            float burstInterval = DefaultBurstInterval,
            float yaw = DefaultYaw,
            float pitch = DefaultPitch,
            float linger = DefaultLinger,
            float stun = DefaultStun,
            float knock = DefaultKnock,
            ShotPatternSpec then = null)
        {
            Kind = SpecGuard.Defined(kind, nameof(kind));
            Count = SpecGuard.AtLeast(count, 1, nameof(count));
            if (!(spread >= 0f && spread <= 360f))
            {
                throw new ArgumentOutOfRangeException(nameof(spread), spread, "spread must be between 0 and 360 degrees");
            }

            Spread = spread;
            Speed = SpecGuard.NonNegativeFinite(speed, nameof(speed));

            // 無限大を断らないのは、毎刻み目標へ向き直る誘導 (曲がる角度に上限が無い) をこの値で書けるようにするため。
            TurnRate = TurnRateOf(turnRate, nameof(turnRate));
            VerticalTurnRate = verticalTurnRate.HasValue ? TurnRateOf(verticalTurnRate.Value, nameof(verticalTurnRate)) : (float?)null;
            Gravity = SpecGuard.NonNegativeFinite(gravity, nameof(gravity));
            Delay = SpecGuard.NonNegativeFinite(delay, nameof(delay));
            Lifetime = SpecGuard.PositiveFinite(lifetime, nameof(lifetime));
            Damage = SpecGuard.NonNegative(damage, nameof(damage));
            DownPower = SpecGuard.NonNegativeFinite(downPower, nameof(downPower));
            Cooldown = SpecGuard.NonNegativeFinite(cooldown, nameof(cooldown));
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            BurstRadius = SpecGuard.PositiveFinite(burstRadius, nameof(burstRadius));
            Burst = SpecGuard.AtLeast(burst, 1, nameof(burst));
            BurstInterval = SpecGuard.NonNegativeFinite(burstInterval, nameof(burstInterval));
            if (!(yaw >= -180f && yaw <= 180f))
            {
                throw new ArgumentOutOfRangeException(nameof(yaw), yaw, "yaw must be between -180 and 180 degrees");
            }

            Yaw = yaw;
            if (!(pitch >= -90f && pitch <= 90f))
            {
                throw new ArgumentOutOfRangeException(nameof(pitch), pitch, "pitch must be between -90 and 90 degrees");
            }

            Pitch = pitch;
            Linger = SpecGuard.NonNegativeFinite(linger, nameof(linger));
            Stun = SpecGuard.NonNegativeFinite(stun, nameof(stun));
            Knock = SpecGuard.Finite(knock, nameof(knock));
            Then = then;

            // 撃ち方の要の値が 0 だと、書いた種類と違う飛び方 (曲がらない誘導・落ちない弧・進まない弾) になるので断る。
            if (Kind == ShotKind.Homing && !(TurnRate > 0f) && !(VerticalTurnRate > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(turnRate), turnRate, "a homing shot needs a turnRate or verticalTurnRate above 0");
            }

            if (Kind == ShotKind.Arc && !(Gravity > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(gravity), gravity, "an arc shot needs a gravity above 0");
            }

            if ((Kind == ShotKind.Straight || Kind == ShotKind.Homing || Kind == ShotKind.Arc) && !(Speed > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "a " + ShotKinds.NameOf(Kind) + " shot needs a speed above 0");
            }

            // 爆風になる種類は寿命の尽きた所で弾けるので、そのあとに続く段を飛ばす時が無い。
            if (Then != null && (Kind == ShotKind.Pod || Kind == ShotKind.Placed || Kind == ShotKind.Arc))
            {
                throw new ArgumentException("a " + ShotKinds.NameOf(Kind) + " shot cannot go on to a next stage", nameof(then));
            }
        }

        public ShotKind Kind { get; }

        public int Count { get; }

        public float Spread { get; }

        public float Speed { get; }

        public float TurnRate { get; }

        public bool TurnsInstantly => float.IsPositiveInfinity(TurnRate);

        public float? VerticalTurnRate { get; }

        public float Gravity { get; }

        public float Delay { get; }

        public float Lifetime { get; }

        public int Damage { get; }

        // 体力と別に持つのは、受ける側がダウンのしにくさで割ってから足せるようにするため。
        public float DownPower { get; }

        public float Cooldown { get; }

        public float Radius { get; }

        public float BurstRadius { get; }

        public int Burst { get; }

        public float BurstInterval { get; }

        public float Yaw { get; }

        public float Pitch { get; }

        public float Linger { get; }

        // 値だけを持つのは、core が相手の動き方を知らず、止め方を使う側に任せるため。
        public float Stun { get; }

        // 値だけを持つのは、core が相手の動き方を知らず、押し方を使う側に任せるため。
        public float Knock { get; }

        public ShotPatternSpec Then { get; }

        public ShotPatternSpec WithLifetime(float lifetime)
        {
            return new ShotPatternSpec(
                Kind, Count, Spread, Speed, TurnRate, Gravity, Delay, lifetime, Damage, DownPower, Cooldown, Radius, BurstRadius,
                VerticalTurnRate, Burst, BurstInterval, Yaw, Pitch, Linger, Stun, Knock, Then);
        }

        private static float TurnRateOf(float value, string paramName)
        {
            if (!(value >= 0f))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be 0 or more (infinity turns straight to the target each step)");
            }

            return value;
        }
    }
}

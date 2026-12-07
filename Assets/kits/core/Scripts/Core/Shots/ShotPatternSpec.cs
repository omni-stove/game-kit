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
            float burstRadius = DefaultBurstRadius)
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
            if (!(turnRate >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(turnRate), turnRate, "turnRate must be 0 or more (infinity turns straight to the target each step)");
            }

            TurnRate = turnRate;
            Gravity = SpecGuard.NonNegativeFinite(gravity, nameof(gravity));
            Delay = SpecGuard.NonNegativeFinite(delay, nameof(delay));
            Lifetime = SpecGuard.PositiveFinite(lifetime, nameof(lifetime));
            Damage = SpecGuard.NonNegative(damage, nameof(damage));
            DownPower = SpecGuard.NonNegativeFinite(downPower, nameof(downPower));
            Cooldown = SpecGuard.NonNegativeFinite(cooldown, nameof(cooldown));
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            BurstRadius = SpecGuard.PositiveFinite(burstRadius, nameof(burstRadius));

            // 撃ち方の要の値が 0 だと、書いた種類と違う飛び方 (曲がらない誘導・落ちない弧・進まない弾) になるので断る。
            if (Kind == ShotKind.Homing && !(TurnRate > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(turnRate), turnRate, "a homing shot needs a turnRate above 0");
            }

            if (Kind == ShotKind.Arc && !(Gravity > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(gravity), gravity, "an arc shot needs a gravity above 0");
            }

            if ((Kind == ShotKind.Straight || Kind == ShotKind.Homing || Kind == ShotKind.Arc) && !(Speed > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "a " + ShotKinds.NameOf(Kind) + " shot needs a speed above 0");
            }
        }

        public ShotKind Kind { get; }

        public int Count { get; }

        public float Spread { get; }

        public float Speed { get; }

        public float TurnRate { get; }

        public bool TurnsInstantly => float.IsPositiveInfinity(TurnRate);

        public float Gravity { get; }

        public float Delay { get; }

        public float Lifetime { get; }

        public int Damage { get; }

        // 体力と別に持つのは、受ける側がダウンのしにくさで割ってから足せるようにするため。
        public float DownPower { get; }

        public float Cooldown { get; }

        public float Radius { get; }

        public float BurstRadius { get; }
    }
}

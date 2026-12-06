using System;
using GameKit.Core;

namespace Arena.Core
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
            TurnRate = SpecGuard.NonNegativeFinite(turnRate, nameof(turnRate));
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

        // 1 回に撃つ弾を広げる角度 (度)。count が 1 なら使わない。
        public float Spread { get; }

        public float Speed { get; }

        // 誘導が 1 秒に曲がれる角度 (度)。
        public float TurnRate { get; }

        public float Gravity { get; }

        // 撃ってから弾が出るまでの秒数。
        public float Delay { get; }

        public float Lifetime { get; }

        public int Damage { get; }

        // 当てた相手のダウン値に足す量。相手のダウンしにくさで割ってから足す。
        public float DownPower { get; }

        // 撃ってから次を撃てるまでの秒数。
        public float Cooldown { get; }

        // 弾の当たりの球の半径。
        public float Radius { get; }

        // 子機が弾けたときの当たりの球の半径。相手の機体の表面がこの距離に入ると弾ける。pod の他は使わない。
        public float BurstRadius { get; }
    }
}

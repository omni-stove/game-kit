using System;
using GameKit.Core;

namespace RailShooter.Core
{
    // 自機・照準・弾・ロックオン・横転・ゲージの遊びの値。自機の位置は道筋の向きに対する横 (右が +x) と縦 (上が +y) で表す。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const float DefaultAreaHalfWidth = 6f;
        public const float DefaultAreaHalfHeight = 4f;
        public const float DefaultMoveSpeed = 10f;
        public const float DefaultAimDistance = 30f;
        public const float DefaultAimHalfWidth = 8f;
        public const float DefaultAimHalfHeight = 5f;
        public const float DefaultAimSpeed = 16f;
        public const int DefaultHealth = 10;
        public const float DefaultHitRadius = 0.8f;
        public const float DefaultShotSpeed = 120f;
        public const float DefaultShotInterval = 0.12f;
        public const int DefaultShotDamage = 1;
        public const float DefaultShotRadius = 0.4f;
        public const float DefaultShotRange = 150f;
        public const int DefaultLockOnLimit = 6;
        public const float DefaultLockOnDelay = 0.2f;
        public const float DefaultLockOnRadius = 2f;
        public const float DefaultLockOnRange = 120f;
        public const float DefaultHomingSpeed = 60f;
        public const int DefaultHomingDamage = 2;
        public const float DefaultHomingRadius = 0.6f;
        public const float DefaultHomingSeconds = 4f;
        public const float DefaultRollSeconds = 0.6f;
        public const float DefaultRollCooldownSeconds = 0.4f;
        public const float DefaultGaugeMax = 1f;
        public const float DefaultGaugeDrainPerSecond = 0.5f;
        public const float DefaultGaugeRefillPerSecond = 0.25f;
        public const float DefaultGaugeRecover = 0.25f;
        public const float DefaultBoostScale = 2f;
        public const float DefaultBrakeScale = 0.5f;
        public const float DefaultRingRadius = 3f;
        public const int DefaultRingHeal = 3;
        public const int DefaultChainBonus = 100;
        public const int DefaultAccuracyBonus = 1000;

        public const string RollAbilityId = "roll";

        public Spec(
            float areaHalfWidth = DefaultAreaHalfWidth,
            float areaHalfHeight = DefaultAreaHalfHeight,
            float moveSpeed = DefaultMoveSpeed,
            float aimDistance = DefaultAimDistance,
            float aimHalfWidth = DefaultAimHalfWidth,
            float aimHalfHeight = DefaultAimHalfHeight,
            float aimSpeed = DefaultAimSpeed,
            int health = DefaultHealth,
            float hitRadius = DefaultHitRadius,
            float shotSpeed = DefaultShotSpeed,
            float shotInterval = DefaultShotInterval,
            int shotDamage = DefaultShotDamage,
            float shotRadius = DefaultShotRadius,
            float shotRange = DefaultShotRange,
            int lockOnLimit = DefaultLockOnLimit,
            float lockOnDelay = DefaultLockOnDelay,
            float lockOnRadius = DefaultLockOnRadius,
            float lockOnRange = DefaultLockOnRange,
            float homingSpeed = DefaultHomingSpeed,
            int homingDamage = DefaultHomingDamage,
            float homingRadius = DefaultHomingRadius,
            float homingSeconds = DefaultHomingSeconds,
            float rollSeconds = DefaultRollSeconds,
            float rollCooldownSeconds = DefaultRollCooldownSeconds,
            float gaugeMax = DefaultGaugeMax,
            float gaugeDrainPerSecond = DefaultGaugeDrainPerSecond,
            float gaugeRefillPerSecond = DefaultGaugeRefillPerSecond,
            float gaugeRecover = DefaultGaugeRecover,
            float boostScale = DefaultBoostScale,
            float brakeScale = DefaultBrakeScale,
            float ringRadius = DefaultRingRadius,
            int ringHeal = DefaultRingHeal,
            int chainBonus = DefaultChainBonus,
            int accuracyBonus = DefaultAccuracyBonus)
        {
            AreaHalfWidth = SpecGuard.NonNegativeFinite(areaHalfWidth, nameof(areaHalfWidth));
            AreaHalfHeight = SpecGuard.NonNegativeFinite(areaHalfHeight, nameof(areaHalfHeight));
            MoveSpeed = SpecGuard.PositiveFinite(moveSpeed, nameof(moveSpeed));
            AimDistance = SpecGuard.PositiveFinite(aimDistance, nameof(aimDistance));
            AimHalfWidth = SpecGuard.NonNegativeFinite(aimHalfWidth, nameof(aimHalfWidth));
            AimHalfHeight = SpecGuard.NonNegativeFinite(aimHalfHeight, nameof(aimHalfHeight));
            AimSpeed = SpecGuard.PositiveFinite(aimSpeed, nameof(aimSpeed));
            Health = SpecGuard.AtLeast(health, 1, nameof(health));
            HitRadius = SpecGuard.NonNegativeFinite(hitRadius, nameof(hitRadius));
            ShotSpeed = SpecGuard.PositiveFinite(shotSpeed, nameof(shotSpeed));
            ShotInterval = SpecGuard.NonNegativeFinite(shotInterval, nameof(shotInterval));
            ShotDamage = SpecGuard.AtLeast(shotDamage, 1, nameof(shotDamage));
            ShotRadius = SpecGuard.NonNegativeFinite(shotRadius, nameof(shotRadius));
            ShotRange = SpecGuard.PositiveFinite(shotRange, nameof(shotRange));

            // 半径を 0 より大きく寄せるのは、core の ShotPatternSpec が 0 の半径を断るため。寄せた分は当たりの距離の 2 乗で消える。
            NormalShot = new ShotPatternSpec(
                ShotKind.Straight,
                speed: ShotSpeed,
                lifetime: ShotRange / ShotSpeed,
                damage: ShotDamage,
                radius: Math.Max(ShotRadius, float.Epsilon));
            LockOnLimit = SpecGuard.AtLeast(lockOnLimit, 1, nameof(lockOnLimit));
            LockOnDelay = SpecGuard.NonNegativeFinite(lockOnDelay, nameof(lockOnDelay));
            LockOnRadius = SpecGuard.NonNegativeFinite(lockOnRadius, nameof(lockOnRadius));
            LockOnRange = SpecGuard.PositiveFinite(lockOnRange, nameof(lockOnRange));
            HomingSpeed = SpecGuard.PositiveFinite(homingSpeed, nameof(homingSpeed));
            HomingDamage = SpecGuard.AtLeast(homingDamage, 1, nameof(homingDamage));
            // 0 を断るのは、追尾弾を飛ばす core の ShotPatternSpec が当たりの半径に 0 より大きい値を求めるため。
            HomingRadius = SpecGuard.PositiveFinite(homingRadius, nameof(homingRadius));
            HomingSeconds = SpecGuard.PositiveFinite(homingSeconds, nameof(homingSeconds));

            // 誘導の曲がりを無限大にするのは、毎歩狙う敵へまっすぐ向き直る今の追尾弾の動きを変えないため。
            HomingShot = new ShotPatternSpec(
                ShotKind.Homing,
                speed: HomingSpeed,
                turnRate: float.PositiveInfinity,
                lifetime: HomingSeconds,
                damage: HomingDamage,
                radius: HomingRadius);
            RollSeconds = SpecGuard.PositiveFinite(rollSeconds, nameof(rollSeconds));
            RollCooldownSeconds = SpecGuard.NonNegativeFinite(rollCooldownSeconds, nameof(rollCooldownSeconds));

            // 次の横転を待つ秒数を AbilitySlot の待ち (cooldown) でなく回数の戻り (recharge) に持たせるのは、
            // 回数の尽きた間を「次を始められない」とすれば、待ちと回数の 2 つの時計を合わせずに済むため。
            Roll = new AbilitySpec(1, RollSeconds + RollCooldownSeconds, 0f, 0f, RollAbilityId);

            GaugeMax = SpecGuard.PositiveFinite(gaugeMax, nameof(gaugeMax));
            GaugeDrainPerSecond = SpecGuard.PositiveFinite(gaugeDrainPerSecond, nameof(gaugeDrainPerSecond));
            // 0 を断るのは、ゲージを持つ core の StaminaSpec が戻りの速さに 0 より大きい値を求めるため。
            GaugeRefillPerSecond = SpecGuard.PositiveFinite(gaugeRefillPerSecond, nameof(gaugeRefillPerSecond));
            GaugeRecover = SpecGuard.PositiveFinite(gaugeRecover, nameof(gaugeRecover));
            if (GaugeRecover > GaugeMax)
            {
                throw new ArgumentOutOfRangeException(nameof(gaugeRecover), gaugeRecover, "gaugeRecover must be at most gaugeMax, or an empty gauge never comes back");
            }

            // 戻り始めを待たせないのは、使うのをやめた歩からすぐ戻る今のゲージの動きを変えないため。
            Gauge = new StaminaSpec(
                max: GaugeMax,
                sprintCostPerSecond: GaugeDrainPerSecond,
                regenPerSecond: GaugeRefillPerSecond,
                regenDelaySeconds: 0f,
                recoverAmount: GaugeRecover);

            BoostScale = SpecGuard.PositiveFinite(boostScale, nameof(boostScale));
            if (BoostScale < 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(boostScale), boostScale, "boostScale must be at least 1, or boosting slows the flight down");
            }

            BrakeScale = SpecGuard.PositiveFinite(brakeScale, nameof(brakeScale));
            if (BrakeScale > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(brakeScale), brakeScale, "brakeScale must be at most 1, or braking speeds the flight up");
            }

            RingRadius = SpecGuard.NonNegativeFinite(ringRadius, nameof(ringRadius));
            RingHeal = SpecGuard.AtLeast(ringHeal, 1, nameof(ringHeal));
            ChainBonus = SpecGuard.NonNegative(chainBonus, nameof(chainBonus));
            AccuracyBonus = SpecGuard.NonNegative(accuracyBonus, nameof(accuracyBonus));
        }

        public static Spec Default { get; } = new Spec();

        public float AreaHalfWidth { get; }

        public float AreaHalfHeight { get; }

        public float MoveSpeed { get; }

        public float AimDistance { get; }

        // 照準が自機からずれてよい幅。自機の矩形とは別に持つのは、端にいても矩形の外の敵を狙えるようにするため。
        public float AimHalfWidth { get; }

        public float AimHalfHeight { get; }

        public float AimSpeed { get; }

        public int Health { get; }

        public float HitRadius { get; }

        public float ShotSpeed { get; }

        public float ShotInterval { get; }

        public int ShotDamage { get; }

        public float ShotRadius { get; }

        public float ShotRange { get; }

        public ShotPatternSpec NormalShot { get; }

        public int LockOnLimit { get; }

        // ショットを押してから印をつけ始めるまでの秒数。0 にすると、押しただけで照準の下の敵に印がつき、離すと追尾弾も出る。
        public float LockOnDelay { get; }

        public float LockOnRadius { get; }

        public float LockOnRange { get; }

        public float HomingSpeed { get; }

        public int HomingDamage { get; }

        public float HomingRadius { get; }

        public float HomingSeconds { get; }

        public ShotPatternSpec HomingShot { get; }

        public float RollSeconds { get; }

        public float RollCooldownSeconds { get; }

        public AbilitySpec Roll { get; }

        public float GaugeMax { get; }

        public float GaugeDrainPerSecond { get; }

        public float GaugeRefillPerSecond { get; }

        // 使い切ったゲージは、ここまで戻るまで使えない。少し戻った途端に使っては尽きるのを毎歩繰り返さないため。
        public float GaugeRecover { get; }

        public StaminaSpec Gauge { get; }

        public float BoostScale { get; }

        public float BrakeScale { get; }

        // 輪の中心から自機までの、道筋の向きに対する横と縦の距離がこれ以内なら、くぐったとする。
        public float RingRadius { get; }

        public int RingHeal { get; }

        // ロックオンの 1 回の放ちで落とした敵の、2 機目から 1 機ごとに足す点。
        public int ChainBonus { get; }

        // 命中率が 1 のときに足す点。命中率に比例して足す。
        public int AccuracyBonus { get; }
    }
}

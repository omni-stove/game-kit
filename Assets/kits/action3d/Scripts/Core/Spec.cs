using System;
using GameKit.Core;

namespace Action3D.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 重力と踏み切りの速さを直に書かせず高さと時間から出すのは、調整する人が「どれだけ高く・どれだけの間で」跳ぶかで考えるため。
    public sealed class Spec
    {
        public const int DefaultStepsPerSecond = 60;
        public const int DefaultMaxStepsPerFrame = 5;
        public const float DefaultBodyRadius = 0.4f;
        public const float DefaultBodyHeight = 1.6f;
        public const float DefaultRunSpeed = 8f;
        public const float DefaultAcceleration = 40f;
        public const float DefaultDeceleration = 60f;
        public const float DefaultTurnDegreesPerSecond = 720f;
        public const float DefaultAirControl = 0.6f;
        public const float DefaultJumpHeight = 3f;
        public const float DefaultJumpApexSeconds = 0.4f;
        public const float DefaultJumpCutFactor = 0.4f;
        public const float DefaultMaxFallSpeed = 25f;
        public const float DefaultCoyoteSeconds = 0.1f;
        public const float DefaultJumpBufferSeconds = 0.12f;
        public const float DefaultDoubleJumpHeight = 2f;
        public const int DefaultAirJumps = 1;
        public const float DefaultWallJumpHeight = 2.5f;
        public const float DefaultWallJumpSpeed = 7f;
        public const float DefaultWallJumpLockSeconds = 0.2f;
        public const float DefaultGroundPoundHangSeconds = 0.15f;
        public const float DefaultGroundPoundSpeed = 30f;
        public const int DefaultMaxHealth = 3;
        public const int DefaultLives = 3;
        public const int DefaultCoinsPerHeal = 10;
        public const float DefaultPickupRadius = 0.5f;
        public const float DefaultInvulnerableSeconds = 1.5f;
        public const float DefaultKnockbackSpeed = 6f;
        public const float DefaultKnockbackHeight = 1f;
        public const float DefaultKnockbackSeconds = 0.3f;
        public const float DefaultStompBounceHeight = 1.5f;
        public const int DefaultFallDamage = 1;

        public static readonly Spec Default = new Spec();

        public Spec(
            int stepsPerSecond = DefaultStepsPerSecond,
            int maxStepsPerFrame = DefaultMaxStepsPerFrame,
            float bodyRadius = DefaultBodyRadius,
            float bodyHeight = DefaultBodyHeight,
            float runSpeed = DefaultRunSpeed,
            float acceleration = DefaultAcceleration,
            float deceleration = DefaultDeceleration,
            float turnDegreesPerSecond = DefaultTurnDegreesPerSecond,
            float airControl = DefaultAirControl,
            float jumpHeight = DefaultJumpHeight,
            float jumpApexSeconds = DefaultJumpApexSeconds,
            float jumpCutFactor = DefaultJumpCutFactor,
            float maxFallSpeed = DefaultMaxFallSpeed,
            float coyoteSeconds = DefaultCoyoteSeconds,
            float jumpBufferSeconds = DefaultJumpBufferSeconds,
            float doubleJumpHeight = DefaultDoubleJumpHeight,
            int airJumps = DefaultAirJumps,
            float wallJumpHeight = DefaultWallJumpHeight,
            float wallJumpSpeed = DefaultWallJumpSpeed,
            float wallJumpLockSeconds = DefaultWallJumpLockSeconds,
            float groundPoundHangSeconds = DefaultGroundPoundHangSeconds,
            float groundPoundSpeed = DefaultGroundPoundSpeed,
            int maxHealth = DefaultMaxHealth,
            int lives = DefaultLives,
            int coinsPerHeal = DefaultCoinsPerHeal,
            float pickupRadius = DefaultPickupRadius,
            float invulnerableSeconds = DefaultInvulnerableSeconds,
            float knockbackSpeed = DefaultKnockbackSpeed,
            float knockbackHeight = DefaultKnockbackHeight,
            float knockbackSeconds = DefaultKnockbackSeconds,
            float stompBounceHeight = DefaultStompBounceHeight,
            int fallDamage = DefaultFallDamage)
        {
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
            BodyRadius = SpecGuard.PositiveFinite(bodyRadius, nameof(bodyRadius));
            BodyHeight = SpecGuard.PositiveFinite(bodyHeight, nameof(bodyHeight));
            RunSpeed = SpecGuard.PositiveFinite(runSpeed, nameof(runSpeed));
            Acceleration = SpecGuard.PositiveFinite(acceleration, nameof(acceleration));
            Deceleration = SpecGuard.PositiveFinite(deceleration, nameof(deceleration));
            TurnDegreesPerSecond = SpecGuard.PositiveFinite(turnDegreesPerSecond, nameof(turnDegreesPerSecond));
            AirControl = SpecGuard.Fraction(airControl, nameof(airControl));
            JumpHeight = SpecGuard.PositiveFinite(jumpHeight, nameof(jumpHeight));
            JumpApexSeconds = SpecGuard.PositiveFinite(jumpApexSeconds, nameof(jumpApexSeconds));
            JumpCutFactor = SpecGuard.Fraction(jumpCutFactor, nameof(jumpCutFactor));
            MaxFallSpeed = SpecGuard.PositiveFinite(maxFallSpeed, nameof(maxFallSpeed));
            CoyoteSeconds = SpecGuard.NonNegativeFinite(coyoteSeconds, nameof(coyoteSeconds));
            JumpBufferSeconds = SpecGuard.NonNegativeFinite(jumpBufferSeconds, nameof(jumpBufferSeconds));
            DoubleJumpHeight = SpecGuard.PositiveFinite(doubleJumpHeight, nameof(doubleJumpHeight));
            AirJumps = SpecGuard.NonNegative(airJumps, nameof(airJumps));
            WallJumpHeight = SpecGuard.PositiveFinite(wallJumpHeight, nameof(wallJumpHeight));
            WallJumpSpeed = SpecGuard.PositiveFinite(wallJumpSpeed, nameof(wallJumpSpeed));
            WallJumpLockSeconds = SpecGuard.NonNegativeFinite(wallJumpLockSeconds, nameof(wallJumpLockSeconds));
            GroundPoundHangSeconds = SpecGuard.NonNegativeFinite(groundPoundHangSeconds, nameof(groundPoundHangSeconds));
            GroundPoundSpeed = SpecGuard.PositiveFinite(groundPoundSpeed, nameof(groundPoundSpeed));
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Lives = SpecGuard.AtLeast(lives, 1, nameof(lives));
            CoinsPerHeal = SpecGuard.AtLeast(coinsPerHeal, 1, nameof(coinsPerHeal));
            PickupRadius = SpecGuard.PositiveFinite(pickupRadius, nameof(pickupRadius));
            InvulnerableSeconds = SpecGuard.NonNegativeFinite(invulnerableSeconds, nameof(invulnerableSeconds));
            KnockbackSpeed = SpecGuard.NonNegativeFinite(knockbackSpeed, nameof(knockbackSpeed));
            KnockbackHeight = SpecGuard.NonNegativeFinite(knockbackHeight, nameof(knockbackHeight));
            KnockbackSeconds = SpecGuard.NonNegativeFinite(knockbackSeconds, nameof(knockbackSeconds));
            StompBounceHeight = SpecGuard.PositiveFinite(stompBounceHeight, nameof(stompBounceHeight));
            FallDamage = SpecGuard.NonNegative(fallDamage, nameof(fallDamage));

            Gravity = 2f * JumpHeight / (JumpApexSeconds * JumpApexSeconds);
            if (float.IsInfinity(Gravity))
            {
                throw new ArgumentOutOfRangeException(nameof(jumpApexSeconds), jumpApexSeconds, "jumpApexSeconds is too short for jumpHeight");
            }

            JumpSpeed = 2f * JumpHeight / JumpApexSeconds;
            DoubleJumpSpeed = (float)Math.Sqrt(2.0 * Gravity * DoubleJumpHeight);
            WallJumpVerticalSpeed = (float)Math.Sqrt(2.0 * Gravity * WallJumpHeight);
            if (float.IsInfinity(JumpSpeed) || float.IsInfinity(DoubleJumpSpeed) || float.IsInfinity(WallJumpVerticalSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(jumpHeight), jumpHeight, "jumpHeight is too large");
            }

            KnockbackVerticalSpeed = (float)Math.Sqrt(2.0 * Gravity * KnockbackHeight);
            if (float.IsInfinity(KnockbackVerticalSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(knockbackHeight), knockbackHeight, "knockbackHeight is too large");
            }

            StompBounceSpeed = (float)Math.Sqrt(2.0 * Gravity * StompBounceHeight);
            if (float.IsInfinity(StompBounceSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(stompBounceHeight), stompBounceHeight, "stompBounceHeight is too large");
            }
        }

        // 1 秒に進める固定の刻みの数。描画の間隔によらず同じ入力で同じ動きにするため、動きはこの刻みでだけ進める。
        public int StepsPerSecond { get; }

        // 1 フレームで進める刻みの上限。重いフレームの後に刻みを溜め込んで、さらに重くなるのを防ぐ。
        public int MaxStepsPerFrame { get; }

        // 体の当たりは縦に立てた箱で、足元の中心から前後左右へこの長さだけ広がる。
        public float BodyRadius { get; }

        public float BodyHeight { get; }

        public float RunSpeed { get; }

        public float Acceleration { get; }

        public float Deceleration { get; }

        // 走りながら向きを変えるとき、1 秒に回れる角度。止まっているときは入力の向きへすぐ向く。
        public float TurnDegreesPerSecond { get; }

        // 空中で加速・減速・旋回が地上の何割効くか。0 なら跳んだ後は向きも速さも変えられない。
        public float AirControl { get; }

        // ジャンプを押し続けたときの最高点の、足場からの高さ。
        public float JumpHeight { get; }

        // 踏み切ってから最高点に着くまでの秒数。重力はこれと高さから決まる。
        public float JumpApexSeconds { get; }

        // 上がっている間にジャンプを離したとき、上向きの速さに掛ける割合。小さいほど低く止まる。
        public float JumpCutFactor { get; }

        public float MaxFallSpeed { get; }

        // 足場を離れた後もまだ地上のジャンプができる秒数。
        public float CoyoteSeconds { get; }

        // 着地の前に押したジャンプを覚えておく秒数。
        public float JumpBufferSeconds { get; }

        public float DoubleJumpHeight { get; }

        // 着地までに空中で跳べる回数。0 なら二段ジャンプは無い。
        public int AirJumps { get; }

        public float WallJumpHeight { get; }

        // 壁ジャンプで壁から離れる向きに出す水平の速さ。
        public float WallJumpSpeed { get; }

        // 壁ジャンプの後、移動の入力を効かせない秒数。すぐ壁へ押し戻されて同じ壁に張り付かないようにする。
        public float WallJumpLockSeconds { get; }

        // 踏みつけを始めてから真下へ落ち始めるまで、空中に止まる秒数。
        public float GroundPoundHangSeconds { get; }

        // 踏みつけで真下へ落ちる速さ。落ちる速さの上限とは別に、この速さで落ちる。
        public float GroundPoundSpeed { get; }

        // ゲームを始めたとき、ステージに入るとき、残機を 1 つ失ってハブに戻ったときの体力。
        public int MaxHealth { get; }

        // 体力が尽きてもハブから遊び直せる回数を含めた残機。全部尽きたら負け。
        public int Lives { get; }

        // 1 回のステージの中でコインをこの数取るごとに、体力が 1 戻る。
        public int CoinsPerHeal { get; }

        // 星とコインは置いた点を中心に、前後左右と上下へこの長さだけ広がる箱で取る。
        public float PickupRadius { get; }

        // 体力を失ってから、また敵に触れて体力を失うようになるまでの秒数。
        public float InvulnerableSeconds { get; }

        // 敵に触れて体力を失ったとき、敵から離れる向きに出す水平の速さ。
        public float KnockbackSpeed { get; }

        // はじかれたときに浮く高さ。
        public float KnockbackHeight { get; }

        // はじかれた後、移動の入力を効かせない秒数。
        public float KnockbackSeconds { get; }

        // 敵を上から踏んだとき、跳ね上がる高さ。
        public float StompBounceHeight { get; }

        // ステージの下へ落ちて戻るときに失う体力。0 なら落ちても体力は減らない。
        public int FallDamage { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        // 踏みつけで空中に止まる刻みの数。秒から刻みを引いていくと、浮動小数の誤差で刻みが 1 つ増えたり減ったりするので、刻みの数で数える。
        public int GroundPoundHangSteps => Math.Max(0, (int)Math.Ceiling((GroundPoundHangSeconds * (double)StepsPerSecond) - 1e-3));

        public float Gravity { get; }

        public float JumpSpeed { get; }

        public float DoubleJumpSpeed { get; }

        public float WallJumpVerticalSpeed { get; }

        public float KnockbackVerticalSpeed { get; }

        public float StompBounceSpeed { get; }
    }
}

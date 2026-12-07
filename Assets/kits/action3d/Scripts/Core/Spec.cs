using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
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
        public const float DefaultBlinkSeconds = HitInvulnerability.DefaultBlinkSeconds;
        public const float DefaultPickupSpinDegreesPerSecond = 90f;

        // Default より先に置くのは、静的な値は書いた順に作られ、Default を作るときに要るため。
        public static readonly JumpArc DefaultJump = new JumpArc(DefaultJumpHeight, DefaultJumpApexSeconds);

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
            JumpArc jump = null,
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
            int fallDamage = DefaultFallDamage,
            float blinkSeconds = DefaultBlinkSeconds,
            float pickupSpinDegreesPerSecond = DefaultPickupSpinDegreesPerSecond)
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
            Jump = jump ?? DefaultJump;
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
            BlinkSeconds = SpecGuard.PositiveFinite(blinkSeconds, nameof(blinkSeconds));
            PickupSpinDegreesPerSecond = SpecGuard.Finite(pickupSpinDegreesPerSecond, nameof(pickupSpinDegreesPerSecond));

            DoubleJumpSpeed = Jump.SpeedFor(DoubleJumpHeight, nameof(doubleJumpHeight));
            WallJumpVerticalSpeed = Jump.SpeedFor(WallJumpHeight, nameof(wallJumpHeight));
            KnockbackVerticalSpeed = Jump.SpeedFor(KnockbackHeight, nameof(knockbackHeight));
            StompBounceSpeed = Jump.SpeedFor(StompBounceHeight, nameof(stompBounceHeight));
        }

        // 動きを描画のフレームでなく固定の刻みでだけ進めるのは、描画の間隔によらず同じ入力で同じ動きにするため。
        public int StepsPerSecond { get; }

        // 上限を置くのは、重いフレームの後に刻みを溜め込んで、さらに重くなるのを防ぐため。
        public int MaxStepsPerFrame { get; }

        public float BodyRadius { get; }

        public float BodyHeight { get; }

        public float RunSpeed { get; }

        public float Acceleration { get; }

        public float Deceleration { get; }

        public float TurnDegreesPerSecond { get; }

        public float AirControl { get; }

        public JumpArc Jump { get; }

        public float JumpHeight => Jump.JumpHeight;

        public float JumpApexSeconds => Jump.JumpApexSeconds;

        public float JumpCutFactor { get; }

        public float MaxFallSpeed { get; }

        public float CoyoteSeconds { get; }

        public float JumpBufferSeconds { get; }

        public float DoubleJumpHeight { get; }

        public int AirJumps { get; }

        public float WallJumpHeight { get; }

        public float WallJumpSpeed { get; }

        // 壁ジャンプの後に入力を止めるのは、すぐ壁へ押し戻されて同じ壁に張り付かないようにするため。
        public float WallJumpLockSeconds { get; }

        public float GroundPoundHangSeconds { get; }

        public float GroundPoundSpeed { get; }

        public int MaxHealth { get; }

        public int Lives { get; }

        public int CoinsPerHeal { get; }

        public float PickupRadius { get; }

        public float InvulnerableSeconds { get; }

        public float KnockbackSpeed { get; }

        public float KnockbackHeight { get; }

        public float KnockbackSeconds { get; }

        public float StompBounceHeight { get; }

        public int FallDamage { get; }

        public float BlinkSeconds { get; }

        public float PickupSpinDegreesPerSecond { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        // 踏みつけで空中に止まる刻みの数。秒から刻みを引いていくと、浮動小数の誤差で刻みが 1 つ増えたり減ったりするので、刻みの数で数える。
        // 0 秒を FixedStep.TicksFor に渡さないのは、0 秒でも 1 刻み止まり、止まらずに落とす設定ができなくなるため。
        public int GroundPoundHangSteps => GroundPoundHangSeconds > 0f ? FixedStep.TicksFor(GroundPoundHangSeconds, StepsPerSecond) : 0;

        public float Gravity => Jump.Gravity;

        public float JumpSpeed => Jump.JumpSpeed;

        public float DoubleJumpSpeed { get; }

        public float WallJumpVerticalSpeed { get; }

        public float KnockbackVerticalSpeed { get; }

        public float StompBounceSpeed { get; }
    }
}

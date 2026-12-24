using GameKit.Core;
using GameKit.World;

namespace Platformer.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const int DefaultStepsPerSecond = 60;
        public const int DefaultMaxStepsPerFrame = 5;
        public const float DefaultBodyWidth = 0.75f;
        public const float DefaultBodyHeight = 1.5f;
        public const float DefaultRunSpeed = 8f;
        public const float DefaultGroundAcceleration = 80f;
        public const float DefaultGroundDeceleration = 100f;
        public const float DefaultAirControl = 0.6f;
        public const float DefaultJumpHeight = 3.5f;
        public const float DefaultJumpApexSeconds = 0.4f;
        public const float DefaultJumpCutFactor = 0.4f;
        public const float DefaultMaxFallSpeed = 20f;
        public const float DefaultCoyoteSeconds = 0.1f;
        public const float DefaultJumpBufferSeconds = 0.12f;
        public const float DefaultWallSlideSpeed = 3f;
        public const float DefaultWallJumpHeight = 3f;
        public const float DefaultWallJumpSpeed = 9f;
        public const float DefaultWallJumpLockSeconds = 0.15f;
        public const float DefaultDoubleJumpHeight = 2.5f;
        public const int DefaultAirJumps = 1;
        public const float DefaultDashSpeed = 20f;
        public const float DefaultDashSeconds = 0.15f;
        public const float DefaultDashCooldownSeconds = 0.3f;
        public const int DefaultPlayerMaxHealth = 5;
        public const float DefaultInvulnerableSeconds = 1f;
        public const float DefaultKnockbackSpeed = 6f;
        public const float DefaultKnockbackHeight = 1f;
        public const float DefaultKnockbackSeconds = 0.25f;
        public const float DefaultAttackReach = 1.25f;
        public const float DefaultAttackHeight = 1f;
        public const int DefaultAttackDamage = 1;
        public const float DefaultAttackSeconds = 0.15f;
        public const float DefaultAttackCooldownSeconds = 0.35f;
        public const int DefaultSpikeDamage = 1;
        public const float DefaultCameraHeight = 12f;
        public const float DefaultCameraDistance = 10f;
        public const float DefaultBlinkSeconds = HitInvulnerability.DefaultBlinkSeconds;
        public const bool DefaultGhost = true;

        // Default より先に置くのは、静的な値は書いた順に作られ、Default を作るときに要るため。
        public static readonly JumpArc DefaultJump = new JumpArc(DefaultJumpHeight, DefaultJumpApexSeconds);

        // 状態キーと同じ Id のクリップを流す。差し替えの prefab のクリップを状態の名前で作れば、表を書かずに済む。
        public static readonly FlipbookStateMap DefaultFlipbookStates = new FlipbookStateMap(new[]
        {
            new FlipbookStateClip(ActorStates.Idle, ActorStates.Idle),
            new FlipbookStateClip(ActorStates.Run, ActorStates.Run),
            new FlipbookStateClip(ActorStates.Jump, ActorStates.Jump),
            new FlipbookStateClip(ActorStates.Fall, ActorStates.Fall),
            new FlipbookStateClip(ActorStates.Attack, ActorStates.Attack),
            new FlipbookStateClip(ActorStates.Defeated, ActorStates.Defeated),
        });

        public static readonly Spec Default = new Spec();

        public Spec(
            int stepsPerSecond = DefaultStepsPerSecond,
            int maxStepsPerFrame = DefaultMaxStepsPerFrame,
            float bodyWidth = DefaultBodyWidth,
            float bodyHeight = DefaultBodyHeight,
            float runSpeed = DefaultRunSpeed,
            float groundAcceleration = DefaultGroundAcceleration,
            float groundDeceleration = DefaultGroundDeceleration,
            float airControl = DefaultAirControl,
            JumpArc jump = null,
            float jumpCutFactor = DefaultJumpCutFactor,
            float maxFallSpeed = DefaultMaxFallSpeed,
            float coyoteSeconds = DefaultCoyoteSeconds,
            float jumpBufferSeconds = DefaultJumpBufferSeconds,
            float wallSlideSpeed = DefaultWallSlideSpeed,
            float wallJumpHeight = DefaultWallJumpHeight,
            float wallJumpSpeed = DefaultWallJumpSpeed,
            float wallJumpLockSeconds = DefaultWallJumpLockSeconds,
            float doubleJumpHeight = DefaultDoubleJumpHeight,
            int airJumps = DefaultAirJumps,
            float dashSpeed = DefaultDashSpeed,
            float dashSeconds = DefaultDashSeconds,
            float dashCooldownSeconds = DefaultDashCooldownSeconds,
            int playerMaxHealth = DefaultPlayerMaxHealth,
            float invulnerableSeconds = DefaultInvulnerableSeconds,
            float knockbackSpeed = DefaultKnockbackSpeed,
            float knockbackHeight = DefaultKnockbackHeight,
            float knockbackSeconds = DefaultKnockbackSeconds,
            float attackReach = DefaultAttackReach,
            float attackHeight = DefaultAttackHeight,
            int attackDamage = DefaultAttackDamage,
            float attackSeconds = DefaultAttackSeconds,
            float attackCooldownSeconds = DefaultAttackCooldownSeconds,
            int spikeDamage = DefaultSpikeDamage,
            float cameraHeight = DefaultCameraHeight,
            float cameraDistance = DefaultCameraDistance,
            float blinkSeconds = DefaultBlinkSeconds,
            FlipbookStateMap flipbookStates = null,
            bool ghost = DefaultGhost)
        {
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
            BodyWidth = SpecGuard.PositiveFinite(bodyWidth, nameof(bodyWidth));
            BodyHeight = SpecGuard.PositiveFinite(bodyHeight, nameof(bodyHeight));
            RunSpeed = SpecGuard.PositiveFinite(runSpeed, nameof(runSpeed));
            GroundAcceleration = SpecGuard.PositiveFinite(groundAcceleration, nameof(groundAcceleration));
            GroundDeceleration = SpecGuard.PositiveFinite(groundDeceleration, nameof(groundDeceleration));
            AirControl = SpecGuard.Fraction(airControl, nameof(airControl));
            Jump = jump ?? DefaultJump;
            JumpCutFactor = SpecGuard.Fraction(jumpCutFactor, nameof(jumpCutFactor));
            MaxFallSpeed = SpecGuard.PositiveFinite(maxFallSpeed, nameof(maxFallSpeed));
            CoyoteSeconds = SpecGuard.NonNegativeFinite(coyoteSeconds, nameof(coyoteSeconds));
            JumpBufferSeconds = SpecGuard.NonNegativeFinite(jumpBufferSeconds, nameof(jumpBufferSeconds));
            WallSlideSpeed = SpecGuard.PositiveFinite(wallSlideSpeed, nameof(wallSlideSpeed));
            WallJumpHeight = SpecGuard.PositiveFinite(wallJumpHeight, nameof(wallJumpHeight));
            WallJumpSpeed = SpecGuard.PositiveFinite(wallJumpSpeed, nameof(wallJumpSpeed));
            WallJumpLockSeconds = SpecGuard.NonNegativeFinite(wallJumpLockSeconds, nameof(wallJumpLockSeconds));
            DoubleJumpHeight = SpecGuard.PositiveFinite(doubleJumpHeight, nameof(doubleJumpHeight));
            AirJumps = SpecGuard.NonNegative(airJumps, nameof(airJumps));
            DashSpeed = SpecGuard.PositiveFinite(dashSpeed, nameof(dashSpeed));
            DashSeconds = SpecGuard.PositiveFinite(dashSeconds, nameof(dashSeconds));
            DashCooldownSeconds = SpecGuard.NonNegativeFinite(dashCooldownSeconds, nameof(dashCooldownSeconds));
            PlayerMaxHealth = SpecGuard.AtLeast(playerMaxHealth, 1, nameof(playerMaxHealth));
            InvulnerableSeconds = SpecGuard.NonNegativeFinite(invulnerableSeconds, nameof(invulnerableSeconds));
            KnockbackSpeed = SpecGuard.NonNegativeFinite(knockbackSpeed, nameof(knockbackSpeed));
            KnockbackHeight = SpecGuard.NonNegativeFinite(knockbackHeight, nameof(knockbackHeight));
            KnockbackSeconds = SpecGuard.NonNegativeFinite(knockbackSeconds, nameof(knockbackSeconds));
            AttackReach = SpecGuard.PositiveFinite(attackReach, nameof(attackReach));
            AttackHeight = SpecGuard.PositiveFinite(attackHeight, nameof(attackHeight));
            AttackDamage = SpecGuard.AtLeast(attackDamage, 1, nameof(attackDamage));
            AttackSeconds = SpecGuard.PositiveFinite(attackSeconds, nameof(attackSeconds));
            AttackCooldownSeconds = SpecGuard.NonNegativeFinite(attackCooldownSeconds, nameof(attackCooldownSeconds));
            SpikeDamage = SpecGuard.NonNegative(spikeDamage, nameof(spikeDamage));
            CameraHeight = SpecGuard.PositiveFinite(cameraHeight, nameof(cameraHeight));
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            BlinkSeconds = SpecGuard.PositiveFinite(blinkSeconds, nameof(blinkSeconds));
            FlipbookStates = flipbookStates ?? DefaultFlipbookStates;
            Ghost = ghost;

            WallJumpVerticalSpeed = Jump.SpeedFor(WallJumpHeight, nameof(wallJumpHeight));
            DoubleJumpSpeed = Jump.SpeedFor(DoubleJumpHeight, nameof(doubleJumpHeight));
            KnockbackVerticalSpeed = Jump.SpeedFor(KnockbackHeight, nameof(knockbackHeight));
        }

        // 動きを固定の刻みでだけ進めるのは、描画の間隔によらず同じ入力で同じ動きにするため。
        public int StepsPerSecond { get; }

        // 1 フレームの刻みに上限を置くのは、重いフレームの後に刻みを溜め込んで、さらに重くなるのを防ぐため。
        public int MaxStepsPerFrame { get; }

        public float BodyWidth { get; }

        public float BodyHeight { get; }

        public float RunSpeed { get; }

        public float GroundAcceleration { get; }

        public float GroundDeceleration { get; }

        public float AirControl { get; }

        public JumpArc Jump { get; }

        public float JumpHeight => Jump.JumpHeight;

        public float JumpApexSeconds => Jump.JumpApexSeconds;

        public float JumpCutFactor { get; }

        public float MaxFallSpeed { get; }

        public float CoyoteSeconds { get; }

        public float JumpBufferSeconds { get; }

        public float WallSlideSpeed { get; }

        public float WallJumpHeight { get; }

        public float WallJumpSpeed { get; }

        // 壁ジャンプの後に左右の入力を効かせないのは、すぐ壁へ押し戻されて同じ壁に張り付かないようにするため。
        public float WallJumpLockSeconds { get; }

        public float DoubleJumpHeight { get; }

        public int AirJumps { get; }

        public float DashSpeed { get; }

        public float DashSeconds { get; }

        public float DashCooldownSeconds { get; }

        public int PlayerMaxHealth { get; }

        // 被弾の後にしばらく次の被弾を受けないのは、重なったままの敵から刻みごとに削られないようにするため。
        public float InvulnerableSeconds { get; }

        public float KnockbackSpeed { get; }

        public float KnockbackHeight { get; }

        public float KnockbackSeconds { get; }

        public float AttackReach { get; }

        public float AttackHeight { get; }

        public int AttackDamage { get; }

        public float AttackSeconds { get; }

        public float AttackCooldownSeconds { get; }

        public int SpikeDamage { get; }

        public float CameraHeight { get; }

        public float CameraDistance { get; }

        public float BlinkSeconds { get; }

        // 自機と敵の差し替えに SpriteFlipbook があるとき、ActorStates のキーから流すクリップの Id を引く表。自機と敵で同じ表を使う。
        public FlipbookStateMap FlipbookStates { get; }

        // 一番速くゴールした回の自機を、次に始めから遊ぶときに重ねて見せるか。見せなくても記録は残す。
        public bool Ghost { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        // ダッシュを秒でなく刻みの数で数えるのは、秒から刻みを引いていくと浮動小数の誤差で刻みが 1 つ増えたり減ったりするため。
        public int DashSteps => FixedStep.TicksFor(DashSeconds, StepsPerSecond);

        public float Gravity => Jump.Gravity;

        public float JumpSpeed => Jump.JumpSpeed;

        public float WallJumpVerticalSpeed { get; }

        public float DoubleJumpSpeed { get; }

        public float KnockbackVerticalSpeed { get; }
    }
}

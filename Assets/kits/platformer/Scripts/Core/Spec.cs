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

        // Default より先に置くのは、静的な値は書いた順に作られ、Default を作るときに要るため。
        public static readonly JumpArc DefaultJump = new JumpArc(DefaultJumpHeight, DefaultJumpApexSeconds);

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
            float blinkSeconds = DefaultBlinkSeconds)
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

            WallJumpVerticalSpeed = Jump.SpeedFor(WallJumpHeight, nameof(wallJumpHeight));
            DoubleJumpSpeed = Jump.SpeedFor(DoubleJumpHeight, nameof(doubleJumpHeight));
            KnockbackVerticalSpeed = Jump.SpeedFor(KnockbackHeight, nameof(knockbackHeight));
        }

        // 1 秒に進める固定の刻みの数。描画の間隔によらず同じ入力で同じ動きにするため、動きはこの刻みでだけ進める。
        public int StepsPerSecond { get; }

        // 1 フレームで進める刻みの上限。重いフレームの後に刻みを溜め込んで、さらに重くなるのを防ぐ。
        public int MaxStepsPerFrame { get; }

        public float BodyWidth { get; }

        public float BodyHeight { get; }

        public float RunSpeed { get; }

        public float GroundAcceleration { get; }

        public float GroundDeceleration { get; }

        // 空中で加速・減速が地上の何割効くか。0 なら跳んだ後は向きを変えられない。
        public float AirControl { get; }

        // ジャンプを押し続けたときの最高点の高さと、そこへ着くまでの秒数。重力と踏み切りの速さはここから決まる。
        public JumpArc Jump { get; }

        public float JumpHeight => Jump.JumpHeight;

        public float JumpApexSeconds => Jump.JumpApexSeconds;

        // 上がっている間にジャンプを離したとき、上向きの速さに掛ける割合。小さいほど低く止まる。
        public float JumpCutFactor { get; }

        public float MaxFallSpeed { get; }

        // 足場を離れた後もまだ地上のジャンプができる秒数。
        public float CoyoteSeconds { get; }

        // 着地の前に押したジャンプを覚えておく秒数。
        public float JumpBufferSeconds { get; }

        // 壁に向けて押しながら落ちるときの落ちる速さの上限。
        public float WallSlideSpeed { get; }

        public float WallJumpHeight { get; }

        // 壁ジャンプで壁から離れる向きに出す横の速さ。
        public float WallJumpSpeed { get; }

        // 壁ジャンプの後、左右の入力を効かせない秒数。すぐ壁へ押し戻されて同じ壁に張り付かないようにする。
        public float WallJumpLockSeconds { get; }

        public float DoubleJumpHeight { get; }

        // 着地までに空中で跳べる回数。二段ジャンプの能力が無ければ使わない。
        public int AirJumps { get; }

        public float DashSpeed { get; }

        public float DashSeconds { get; }

        public float DashCooldownSeconds { get; }

        public int PlayerMaxHealth { get; }

        // 被弾の後、次の被弾を受けない秒数。重なったままの敵から刻みごとに削られないようにする。
        public float InvulnerableSeconds { get; }

        // のけぞりで、当てたものから離れる向きに出す横の速さ。
        public float KnockbackSpeed { get; }

        // のけぞりで浮く高さ。
        public float KnockbackHeight { get; }

        // のけぞりの後、左右の入力を効かせない秒数。
        public float KnockbackSeconds { get; }

        // 近接攻撃が体の前の端から届く横の長さ。
        public float AttackReach { get; }

        // 近接攻撃の当たりの高さ。体の縦の真ん中にそろえる。
        public float AttackHeight { get; }

        public int AttackDamage { get; }

        // 振ってから当たりが残る秒数。
        public float AttackSeconds { get; }

        // 振り始めてから次に振れるまでの秒数。
        public float AttackCooldownSeconds { get; }

        // とげに触れたときに受けるダメージ。0 なら触れても何も起きない。
        public int SpikeDamage { get; }

        // カメラが映す縦の長さ。部屋がこれより低ければ部屋をまるごと映し、高ければ自機を追って部屋の端で止める。
        public float CameraHeight { get; }

        // 部屋の面からカメラを手前 (-Z) へ離す長さ。正射影なので映る大きさは変わらず、これより奥にある物は映らない。
        public float CameraDistance { get; }

        // 被弾後の無敵の間に、自機の見た目を点けている間と消している間のそれぞれの秒。
        public float BlinkSeconds { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        // ダッシュが続く刻みの数。秒から刻みを引いていくと、浮動小数の誤差で刻みが 1 つ増えたり減ったりするので、刻みの数で数える。
        public int DashSteps => FixedStep.TicksFor(DashSeconds, StepsPerSecond);

        public float Gravity => Jump.Gravity;

        public float JumpSpeed => Jump.JumpSpeed;

        public float WallJumpVerticalSpeed { get; }

        public float DoubleJumpSpeed { get; }

        public float KnockbackVerticalSpeed { get; }
    }
}

using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const float DefaultPlayerRadius = 0.4f;
        public const float DefaultPlayerHeight = 1.8f;
        public const float DefaultMoveSpeed = 6f;
        public const float DefaultAttackMoveFactor = 0.35f;
        public const float DefaultGravity = 20f;
        public const int DefaultPlayerMaxHealth = 100;
        public const float DefaultDodgeDistance = 4.5f;
        public const float DefaultDodgeSeconds = 0.25f;
        public const int DefaultDodgeCharges = 2;
        public const float DefaultDodgeRechargeSeconds = 1.5f;
        public const float DefaultDodgeCooldownSeconds = 0.35f;
        public const bool DefaultDodgeInvulnerable = true;
        public const float DefaultAttackRange = 1.8f;
        public const float DefaultAttackArcDegrees = 120f;
        public const int DefaultAttackDamage = 34;
        public const float DefaultAttackWindupSeconds = 0.12f;
        public const float DefaultAttackCooldownSeconds = 0.4f;
        public const float DefaultTimeLimitSeconds = 600f;
        public const int DefaultScorePerRoom = 1;
        public const int DefaultStepsPerSecond = 60;
        public const float DefaultHurtPoseSeconds = 0.3f;

        // 6 刻み (0.1 秒) に抑えるのは、止まった後の 1 フレームで進む時間を、固定の刻みに分ける前と同じだけに留めるため。
        public const int DefaultMaxStepsPerFrame = 6;

        public static readonly Vector3 DefaultCameraOffset = new Vector3(0f, 14f, -7f);

        public static readonly AttackSpec DefaultAttack = new AttackSpec(
            DefaultAttackRange, DefaultAttackArcDegrees, DefaultAttackDamage, DefaultAttackWindupSeconds, DefaultAttackCooldownSeconds);

        public static readonly HealthBarSpec DefaultHealthBar = HealthBarSpec.Default;

        // 状態キーと同じ Id のクリップを流し、表に無い状態では止まるクリップへ戻す。絵を入れたクリップの Id をそろえるだけで動くようにするため。
        public static readonly FlipbookStateMap DefaultFlipbookStates = new FlipbookStateMap(
            new[]
            {
                new FlipbookStateClip(Poses.IdleKey, Poses.IdleKey),
                new FlipbookStateClip(Poses.WalkKey, Poses.WalkKey),
                new FlipbookStateClip(Poses.AttackKey, Poses.AttackKey),
                new FlipbookStateClip(Poses.HurtKey, Poses.HurtKey),
                new FlipbookStateClip(Poses.DeadKey, Poses.DeadKey),
            },
            Poses.IdleKey);

        public static readonly Spec Default = new Spec();

        public Spec(
            float playerRadius = DefaultPlayerRadius,
            float playerHeight = DefaultPlayerHeight,
            float moveSpeed = DefaultMoveSpeed,
            float attackMoveFactor = DefaultAttackMoveFactor,
            float gravity = DefaultGravity,
            int playerMaxHealth = DefaultPlayerMaxHealth,
            float slopeLimitDegrees = CapsuleMoverSpec.DefaultSlopeLimitDegrees,
            float stepOffset = CapsuleMoverSpec.DefaultStepOffset,
            float skinWidth = CapsuleMoverSpec.DefaultSkinWidth,
            float dodgeDistance = DefaultDodgeDistance,
            float dodgeSeconds = DefaultDodgeSeconds,
            int dodgeCharges = DefaultDodgeCharges,
            float dodgeRechargeSeconds = DefaultDodgeRechargeSeconds,
            float dodgeCooldownSeconds = DefaultDodgeCooldownSeconds,
            bool dodgeInvulnerable = DefaultDodgeInvulnerable,
            AttackSpec attack = null,
            float timeLimitSeconds = DefaultTimeLimitSeconds,
            Vector3? cameraOffset = null,
            int scorePerRoom = DefaultScorePerRoom,
            HealthBarSpec healthBar = null,
            int stepsPerSecond = DefaultStepsPerSecond,
            int maxStepsPerFrame = DefaultMaxStepsPerFrame,
            float hurtPoseSeconds = DefaultHurtPoseSeconds,
            FlipbookStateMap flipbookStates = null)
        {
            PlayerRadius = SpecGuard.PositiveFinite(playerRadius, nameof(playerRadius));
            PlayerHeight = SpecGuard.PositiveFinite(playerHeight, nameof(playerHeight));
            if (PlayerHeight < PlayerRadius * 2f)
            {
                throw new ArgumentOutOfRangeException(nameof(playerHeight), playerHeight, "playerHeight must be at least twice playerRadius");
            }

            MoveSpeed = SpecGuard.NonNegativeFinite(moveSpeed, nameof(moveSpeed));
            AttackMoveFactor = SpecGuard.Fraction(attackMoveFactor, nameof(attackMoveFactor));
            Gravity = SpecGuard.PositiveFinite(gravity, nameof(gravity));
            PlayerMaxHealth = SpecGuard.AtLeast(playerMaxHealth, 1, nameof(playerMaxHealth));

            // CapsuleMoverSpec の検査に任せず先に確かめるのは、断るときの引数名を JSON の項目名にそろえるため。
            Mover = new CapsuleMoverSpec(
                SpecGuard.Angle(slopeLimitDegrees, nameof(slopeLimitDegrees)),
                SpecGuard.NonNegativeFinite(stepOffset, nameof(stepOffset)),
                SpecGuard.PositiveFinite(skinWidth, nameof(skinWidth)),
                CapsuleMoverSpec.DefaultLayerMask);

            DodgeDistance = SpecGuard.PositiveFinite(dodgeDistance, nameof(dodgeDistance));
            DodgeSeconds = SpecGuard.PositiveFinite(dodgeSeconds, nameof(dodgeSeconds));
            DodgeCharges = SpecGuard.AtLeast(dodgeCharges, 1, nameof(dodgeCharges));

            // AbilitySpec は 0 秒を「戻らない」と読むので、回避が使い切りにならないよう 0 を断る。
            DodgeRechargeSeconds = SpecGuard.PositiveFinite(dodgeRechargeSeconds, nameof(dodgeRechargeSeconds));
            DodgeCooldownSeconds = SpecGuard.NonNegativeFinite(dodgeCooldownSeconds, nameof(dodgeCooldownSeconds));
            DodgeInvulnerable = dodgeInvulnerable;
            Dodge = new AbilitySpec(DodgeCharges, DodgeRechargeSeconds, DodgeCooldownSeconds, 0f);
            Attack = attack ?? DefaultAttack;
            TimeLimitSeconds = SpecGuard.PositiveFinite(timeLimitSeconds, nameof(timeLimitSeconds));
            CameraOffset = SpecGuard.Finite(cameraOffset ?? DefaultCameraOffset, nameof(cameraOffset));
            if (!(CameraOffset.Y > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cameraOffset), CameraOffset, "cameraOffset must be above the player (y > 0) to look down");
            }

            ScorePerRoom = SpecGuard.AtLeast(scorePerRoom, 1, nameof(scorePerRoom));
            HealthBar = healthBar ?? DefaultHealthBar;
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
            HurtPoseSeconds = SpecGuard.NonNegativeFinite(hurtPoseSeconds, nameof(hurtPoseSeconds));
            FlipbookStates = flipbookStates ?? DefaultFlipbookStates;
        }

        public float PlayerRadius { get; }

        public float PlayerHeight { get; }

        public float MoveSpeed { get; }

        // 振りの溜めの間に歩ける速さの割合。0 なら振っている間は止まる。
        public float AttackMoveFactor { get; }

        public float Gravity { get; }

        public int PlayerMaxHealth { get; }

        public CapsuleMoverSpec Mover { get; }

        public float DodgeDistance { get; }

        public float DodgeSeconds { get; }

        public int DodgeCharges { get; }

        public float DodgeRechargeSeconds { get; }

        public float DodgeCooldownSeconds { get; }

        public bool DodgeInvulnerable { get; }

        public AbilitySpec Dodge { get; }

        public AttackSpec Attack { get; }

        public float TimeLimitSeconds { get; }

        public Vector3 CameraOffset { get; }

        // 部屋を 1 つ片付けたときに入る点。部屋の数に掛けた点で勝つ。
        public int ScorePerRoom { get; }

        // 自機と敵の頭の上に浮かべる仮の体力バーの寸法と、頭との隙間。
        public HealthBarSpec HealthBar { get; }

        // 進行を 1 秒に何回の固定の刻みで進めるか。
        public int StepsPerSecond { get; }

        // 1 フレームに進める刻みの上限。超えた分は捨てる。
        public int MaxStepsPerFrame { get; }

        // 当たってから被弾の姿を見せる秒。0 なら被弾の姿を出さない。
        public float HurtPoseSeconds { get; }

        // 自機と敵の姿 (Poses の状態キー) から流すコマ送りのクリップ Id を引く表。
        public FlipbookStateMap FlipbookStates { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        public float DodgeSpeed => DodgeDistance / DodgeSeconds;
    }
}

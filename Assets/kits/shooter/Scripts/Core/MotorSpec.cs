using System;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class MotorSpec
    {
        // プレイヤーの既定 (重力 20 m/s²・ジャンプ 1.2 m) で、平地のジャンプ (約 6.9 m/s) も、乗り越えられる高さ (DefaultVaultMaxHeight) の
        // 段からジャンプして降りたとき (約 9.8 m/s) も減らない値にしてある。同じ重力なら約 3.6 m の段から歩いて降りるまでは減らない。
        public const float DefaultSafeFallSpeed = 12f;

        // 既定の重力 20 m/s² で約 15.6 m の高さから落ちた速さにしてある。
        public const float DefaultLethalFallSpeed = 25f;

        public const float DefaultDodgeDistance = 3f;

        public const float DefaultDodgeSeconds = 0.35f;

        public const float DefaultVaultMaxHeight = 1.2f;

        // 立ち 2 m のプレイヤーが手を伸ばして縁に届く高さにしてある。既定のジャンプ (1.2 m) では上がれない段も、これまではよじ登れる。
        public const float DefaultMantleMaxHeight = 2.2f;

        public const float DefaultDodgeCooldownSeconds = 0.5f;

        // 体の半径 0.5 m で、0.8 m 先の高さ 1 m・厚さ 0.4 m の壁を約 0.65 秒で越える値にしてある。
        public const float DefaultVaultSpeed = 6f;

        public const float DefaultVaultReach = 1.0f;

        public const float DefaultVaultMaxAngleDegrees = 45f;

        public const float DefaultVaultMinHeight = 0.3f;

        public const float DefaultVaultMaxDepth = 1.0f;

        // 乗り越え (DefaultVaultSpeed) の半分で、0.8 m 先の高さ 1.8 m の段を約 1 秒で上がる値にしてある。
        public const float DefaultMantleSpeed = 3f;

        // 三人称で数歩先の壁へ走って入れる距離にしてある。
        public const float DefaultCoverMaxEnterDistance = 4.0f;

        public const float DefaultCoverMaxEnterAngleDegrees = 45f;

        public const float DefaultCoverLowWallHeight = 1.1f;

        public const float DefaultCoverPeekSideDistance = 0.6f;

        public const float DefaultCoverEnterSeconds = 0.15f;

        // 既定のダッシュ (DefaultSprintSpeed) と同じ速さで、4 m 先の壁に 0.5 秒で着く。
        public const float DefaultCoverEnterSpeed = 8f;

        public const float DefaultCoverBackHoldSeconds = 0.2f;

        public const float DefaultCoverPeekSlideSeconds = 0.15f;

        // 足元の Ray (DefaultCoverProbeHeight) に当たる壁はすべて入れるよう、下限は設けない。
        public const float DefaultCoverMinWallHeight = 0f;

        // 低い壁 (DefaultCoverLowWallHeight 未満) にも段差より上で当たる高さにしてある。
        public const float DefaultCoverProbeHeight = 0.5f;

        // 足元の Ray が車体の下の隙間を抜けたとき、車のように浮いた物にも当たる高さで探し直す。低い壁 (DefaultCoverLowWallHeight) より下にしてある。
        public const float DefaultCoverUpperProbeHeight = 0.9f;

        public const float DefaultCoverTopProbeHeight = 3f;

        // スティックの遊びで後ろの入力と見なさないよう、半分より深く倒したときだけにしてある。
        public const float DefaultCoverBackInputThreshold = -0.5f;

        public const float DefaultCoverSideInputDeadZone = 0.1f;

        // 面ちょうどから下ろすと上端の角を外すことがあるので、わずかに壁の内側へ入れてある。
        public const float DefaultCoverTopProbeInset = 0.02f;

        // 壁がわずかに凹凸していても続いていると見なせる長さにしてある。
        public const float DefaultCoverEdgeProbeSlack = 0.3f;

        public const float DefaultLadderTopEntryDepth = 0.3f;

        public const float DefaultLadderMinApproachDot = 0.5f;

        public const float DefaultLadderMinApproachSpeed = 0.5f;

        public const float DefaultLeanSideOffset = 0.4f;
        public const float DefaultLeanAngleDegrees = 15f;
        public const float DefaultLeanSpeed = 6f;

        // 0 なのは、空中でもう一度跳べるかはゲームが決めることで、キットの既定では跳べないままにするため。
        public const int DefaultAirJumps = 0;

        public const float DefaultAirJumpSpeed = 6.5f;

        // 0 なのは、猶予を入れる前のキットと同じく、接地している tick にしか地上のジャンプをしないままにするため。
        public const float DefaultJumpGraceSeconds = 0f;

        public const float DefaultWalkSpeed = 5f;
        public const float DefaultSprintSpeed = 8f;
        public const float DefaultCrouchSpeed = 2.5f;
        public const float DefaultJumpHeight = 1.2f;
        public const float DefaultGravity = 20f;
        public const float DefaultAirControl = 0.1f;

        public static readonly MotorSpec Default = new MotorSpec(
            DefaultWalkSpeed, DefaultSprintSpeed, DefaultJumpHeight, DefaultGravity, DefaultAirControl, DefaultCrouchSpeed);

        public float WalkSpeed { get; }

        public float SprintSpeed { get; }

        public float JumpHeight { get; }

        public float Gravity { get; }

        public float AirControl { get; }

        public float CrouchSpeed { get; }

        public float SafeFallSpeed { get; }

        public float LethalFallSpeed { get; }

        public float DodgeDistance { get; }

        public float DodgeSeconds { get; }

        public float VaultMaxHeight { get; }

        public float MantleMaxHeight { get; }

        public float MantleSpeed { get; }

        public float DodgeCooldownSeconds { get; }

        public float VaultSpeed { get; }

        public float VaultReach { get; }

        public float VaultMaxAngleDegrees { get; }

        public float VaultMinHeight { get; }

        public float VaultMaxDepth { get; }

        public float CoverMaxEnterDistance { get; }

        public float CoverMaxEnterAngleDegrees { get; }

        public float CoverLowWallHeight { get; }

        public float CoverPeekSideDistance { get; }

        public float CoverEnterSeconds { get; }

        public float CoverEnterSpeed { get; }

        public float CoverBackHoldSeconds { get; }

        public float CoverPeekSlideSeconds { get; }

        public float CoverMinWallHeight { get; }

        public float CoverProbeHeight { get; }

        public float CoverUpperProbeHeight { get; }

        public float CoverTopProbeHeight { get; }

        public float CoverBackInputThreshold { get; }

        public float CoverSideInputDeadZone { get; }

        public float CoverTopProbeInset { get; }

        public float CoverEdgeProbeSlack { get; }

        // 上の端からつかまったときに少し下から始めるのは、つかまった瞬間に上の端を越えて降り直さないため。
        public float LadderTopEntryDepth { get; }

        public float LadderMinApproachDot { get; }

        public float LadderMinApproachSpeed { get; }

        public MoveDirectionScale WalkDirection { get; }

        public MoveDirectionScale SprintDirection { get; }

        public CarryLoadSpec CarryLoad { get; }

        public float LeanSideOffset { get; }

        public float LeanAngleDegrees { get; }

        public float LeanSpeed { get; }

        public int AirJumps { get; }

        public float AirJumpSpeed { get; }

        public float JumpGraceSeconds { get; }

        public MotorSpec(
            float walkSpeed,
            float sprintSpeed,
            float jumpHeight,
            float gravity,
            float airControl,
            float crouchSpeed,
            float safeFallSpeed = DefaultSafeFallSpeed,
            float lethalFallSpeed = DefaultLethalFallSpeed,
            float dodgeDistance = DefaultDodgeDistance,
            float dodgeSeconds = DefaultDodgeSeconds,
            float vaultMaxHeight = DefaultVaultMaxHeight,
            float mantleMaxHeight = DefaultMantleMaxHeight,
            float mantleSpeed = DefaultMantleSpeed,
            MoveDirectionScale walkDirection = null,
            MoveDirectionScale sprintDirection = null,
            CarryLoadSpec carryLoad = null,
            float dodgeCooldownSeconds = DefaultDodgeCooldownSeconds,
            float vaultSpeed = DefaultVaultSpeed,
            float vaultReach = DefaultVaultReach,
            float vaultMaxAngleDegrees = DefaultVaultMaxAngleDegrees,
            float vaultMinHeight = DefaultVaultMinHeight,
            float vaultMaxDepth = DefaultVaultMaxDepth,
            float coverMaxEnterDistance = DefaultCoverMaxEnterDistance,
            float coverMaxEnterAngleDegrees = DefaultCoverMaxEnterAngleDegrees,
            float coverLowWallHeight = DefaultCoverLowWallHeight,
            float coverPeekSideDistance = DefaultCoverPeekSideDistance,
            float coverEnterSeconds = DefaultCoverEnterSeconds,
            float coverBackHoldSeconds = DefaultCoverBackHoldSeconds,
            float coverPeekSlideSeconds = DefaultCoverPeekSlideSeconds,
            float ladderTopEntryDepth = DefaultLadderTopEntryDepth,
            float ladderMinApproachDot = DefaultLadderMinApproachDot,
            float ladderMinApproachSpeed = DefaultLadderMinApproachSpeed,
            float leanSideOffset = DefaultLeanSideOffset,
            float leanAngleDegrees = DefaultLeanAngleDegrees,
            float leanSpeed = DefaultLeanSpeed,
            int airJumps = DefaultAirJumps,
            float airJumpSpeed = DefaultAirJumpSpeed,
            float jumpGraceSeconds = DefaultJumpGraceSeconds,
            float coverEnterSpeed = DefaultCoverEnterSpeed,
            float coverMinWallHeight = DefaultCoverMinWallHeight,
            float coverProbeHeight = DefaultCoverProbeHeight,
            float coverUpperProbeHeight = DefaultCoverUpperProbeHeight,
            float coverTopProbeHeight = DefaultCoverTopProbeHeight,
            float coverBackInputThreshold = DefaultCoverBackInputThreshold,
            float coverSideInputDeadZone = DefaultCoverSideInputDeadZone,
            float coverTopProbeInset = DefaultCoverTopProbeInset,
            float coverEdgeProbeSlack = DefaultCoverEdgeProbeSlack)
        {
            if (!(walkSpeed >= 0f) || float.IsInfinity(walkSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(walkSpeed), walkSpeed, "walkSpeed must be finite and not negative");
            }

            if (!(sprintSpeed >= 0f) || float.IsInfinity(sprintSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(sprintSpeed), sprintSpeed, "sprintSpeed must be finite and not negative");
            }

            if (!(jumpHeight >= 0f) || float.IsInfinity(jumpHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(jumpHeight), jumpHeight, "jumpHeight must be finite and not negative");
            }

            if (!(gravity > 0f) || float.IsInfinity(gravity))
            {
                throw new ArgumentOutOfRangeException(nameof(gravity), gravity, "gravity must be finite and positive");
            }

            if (!(airControl >= 0f && airControl <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(airControl), airControl, "airControl must be between 0 and 1");
            }

            if (!(crouchSpeed >= 0f) || float.IsInfinity(crouchSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(crouchSpeed), crouchSpeed, "crouchSpeed must be finite and not negative");
            }

            if (!(safeFallSpeed >= 0f) || float.IsInfinity(safeFallSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(safeFallSpeed), safeFallSpeed, "safeFallSpeed must be finite and not negative");
            }

            // 同じ値を許すと、安全な上限と致死の下限の間でダメージを割り振る幅が 0 になり割り算できない。
            if (!(lethalFallSpeed > safeFallSpeed) || float.IsInfinity(lethalFallSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(lethalFallSpeed), lethalFallSpeed, "lethalFallSpeed must be finite and greater than safeFallSpeed");
            }

            if (!(dodgeDistance >= 0f) || float.IsInfinity(dodgeDistance))
            {
                throw new ArgumentOutOfRangeException(nameof(dodgeDistance), dodgeDistance, "dodgeDistance must be finite and not negative");
            }

            if (!(dodgeSeconds > 0f) || float.IsInfinity(dodgeSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(dodgeSeconds), dodgeSeconds, "dodgeSeconds must be finite and positive");
            }

            if (!(vaultMaxHeight >= 0f) || float.IsInfinity(vaultMaxHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(vaultMaxHeight), vaultMaxHeight, "vaultMaxHeight must be finite and not negative");
            }

            if (!(mantleMaxHeight >= 0f) || float.IsInfinity(mantleMaxHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(mantleMaxHeight), mantleMaxHeight, "mantleMaxHeight must be finite and not negative");
            }

            if (!(mantleSpeed > 0f) || float.IsInfinity(mantleSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(mantleSpeed), mantleSpeed, "mantleSpeed must be finite and positive");
            }

            if (!(dodgeCooldownSeconds >= 0f) || float.IsInfinity(dodgeCooldownSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(dodgeCooldownSeconds), dodgeCooldownSeconds, "dodgeCooldownSeconds must be finite and not negative");
            }

            if (!(vaultSpeed > 0f) || float.IsInfinity(vaultSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(vaultSpeed), vaultSpeed, "vaultSpeed must be finite and positive");
            }

            if (!(vaultReach >= 0f) || float.IsInfinity(vaultReach))
            {
                throw new ArgumentOutOfRangeException(nameof(vaultReach), vaultReach, "vaultReach must be finite and not negative");
            }

            if (!(vaultMaxAngleDegrees >= 0f && vaultMaxAngleDegrees <= 180f))
            {
                throw new ArgumentOutOfRangeException(nameof(vaultMaxAngleDegrees), vaultMaxAngleDegrees, "vaultMaxAngleDegrees must be between 0 and 180");
            }

            if (!(vaultMinHeight >= 0f) || float.IsInfinity(vaultMinHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(vaultMinHeight), vaultMinHeight, "vaultMinHeight must be finite and not negative");
            }

            if (!(vaultMaxDepth >= 0f) || float.IsInfinity(vaultMaxDepth))
            {
                throw new ArgumentOutOfRangeException(nameof(vaultMaxDepth), vaultMaxDepth, "vaultMaxDepth must be finite and not negative");
            }

            SpecGuard.NonNegativeFinite(coverMaxEnterDistance, nameof(coverMaxEnterDistance));
            if (!(coverMaxEnterAngleDegrees >= 0f && coverMaxEnterAngleDegrees <= 180f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coverMaxEnterAngleDegrees), coverMaxEnterAngleDegrees, "coverMaxEnterAngleDegrees must be between 0 and 180");
            }

            SpecGuard.NonNegativeFinite(coverLowWallHeight, nameof(coverLowWallHeight));
            SpecGuard.NonNegativeFinite(coverPeekSideDistance, nameof(coverPeekSideDistance));
            SpecGuard.PositiveFinite(coverEnterSeconds, nameof(coverEnterSeconds));
            SpecGuard.PositiveFinite(coverEnterSpeed, nameof(coverEnterSpeed));
            SpecGuard.NonNegativeFinite(coverBackHoldSeconds, nameof(coverBackHoldSeconds));
            SpecGuard.PositiveFinite(coverPeekSlideSeconds, nameof(coverPeekSlideSeconds));
            SpecGuard.NonNegativeFinite(coverMinWallHeight, nameof(coverMinWallHeight));
            SpecGuard.NonNegativeFinite(coverProbeHeight, nameof(coverProbeHeight));
            SpecGuard.NonNegativeFinite(coverUpperProbeHeight, nameof(coverUpperProbeHeight));

            // 壁を見つけた Ray より低い所から上端を測ると、始点が壁の中に入り、当たった所より低い上端になる。
            if (!(coverTopProbeHeight > 0f && coverTopProbeHeight >= coverProbeHeight && coverTopProbeHeight >= coverUpperProbeHeight)
                || float.IsInfinity(coverTopProbeHeight))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coverTopProbeHeight),
                    coverTopProbeHeight,
                    "coverTopProbeHeight must be finite, positive and not below coverProbeHeight and coverUpperProbeHeight");
            }

            if (!(coverBackInputThreshold >= -1f && coverBackInputThreshold <= 0f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coverBackInputThreshold), coverBackInputThreshold, "coverBackInputThreshold must be between -1 and 0");
            }

            // 1 以上ではスティックをいっぱいに倒しても横の入力にならず、覗く向きを変えられない。
            if (!(coverSideInputDeadZone >= 0f && coverSideInputDeadZone < 1f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coverSideInputDeadZone), coverSideInputDeadZone, "coverSideInputDeadZone must be at least 0 and below 1");
            }

            SpecGuard.NonNegativeFinite(coverTopProbeInset, nameof(coverTopProbeInset));
            SpecGuard.NonNegativeFinite(coverEdgeProbeSlack, nameof(coverEdgeProbeSlack));

            SpecGuard.NonNegativeFinite(ladderTopEntryDepth, nameof(ladderTopEntryDepth));
            if (!(ladderMinApproachDot >= -1f && ladderMinApproachDot <= 1f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ladderMinApproachDot), ladderMinApproachDot, "ladderMinApproachDot must be between -1 and 1");
            }

            SpecGuard.NonNegativeFinite(ladderMinApproachSpeed, nameof(ladderMinApproachSpeed));
            SpecGuard.NonNegativeFinite(leanSideOffset, nameof(leanSideOffset));
            if (!(leanAngleDegrees >= 0f && leanAngleDegrees <= 90f))
            {
                throw new ArgumentOutOfRangeException(nameof(leanAngleDegrees), leanAngleDegrees, "leanAngleDegrees must be between 0 and 90");
            }

            SpecGuard.PositiveFinite(leanSpeed, nameof(leanSpeed));
            if (airJumps < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(airJumps), airJumps, "airJumps must not be negative");
            }

            SpecGuard.NonNegativeFinite(airJumpSpeed, nameof(airJumpSpeed));
            SpecGuard.NonNegativeFinite(jumpGraceSeconds, nameof(jumpGraceSeconds));

            WalkSpeed = walkSpeed;
            SprintSpeed = sprintSpeed;
            JumpHeight = jumpHeight;
            Gravity = gravity;
            AirControl = airControl;
            CrouchSpeed = crouchSpeed;
            SafeFallSpeed = safeFallSpeed;
            LethalFallSpeed = lethalFallSpeed;
            DodgeDistance = dodgeDistance;
            DodgeSeconds = dodgeSeconds;
            VaultMaxHeight = vaultMaxHeight;
            MantleMaxHeight = mantleMaxHeight;
            MantleSpeed = mantleSpeed;
            WalkDirection = walkDirection ?? MoveDirectionScale.Uniform;
            SprintDirection = sprintDirection ?? MoveDirectionScale.DefaultSprint;
            CarryLoad = carryLoad ?? CarryLoadSpec.Default;
            DodgeCooldownSeconds = dodgeCooldownSeconds;
            VaultSpeed = vaultSpeed;
            VaultReach = vaultReach;
            VaultMaxAngleDegrees = vaultMaxAngleDegrees;
            VaultMinHeight = vaultMinHeight;
            VaultMaxDepth = vaultMaxDepth;
            CoverMaxEnterDistance = coverMaxEnterDistance;
            CoverMaxEnterAngleDegrees = coverMaxEnterAngleDegrees;
            CoverLowWallHeight = coverLowWallHeight;
            CoverPeekSideDistance = coverPeekSideDistance;
            CoverEnterSeconds = coverEnterSeconds;
            CoverEnterSpeed = coverEnterSpeed;
            CoverBackHoldSeconds = coverBackHoldSeconds;
            CoverPeekSlideSeconds = coverPeekSlideSeconds;
            CoverMinWallHeight = coverMinWallHeight;
            CoverProbeHeight = coverProbeHeight;
            CoverUpperProbeHeight = coverUpperProbeHeight;
            CoverTopProbeHeight = coverTopProbeHeight;
            CoverBackInputThreshold = coverBackInputThreshold;
            CoverSideInputDeadZone = coverSideInputDeadZone;
            CoverTopProbeInset = coverTopProbeInset;
            CoverEdgeProbeSlack = coverEdgeProbeSlack;
            LadderTopEntryDepth = ladderTopEntryDepth;
            LadderMinApproachDot = ladderMinApproachDot;
            LadderMinApproachSpeed = ladderMinApproachSpeed;
            LeanSideOffset = leanSideOffset;
            LeanAngleDegrees = leanAngleDegrees;
            LeanSpeed = leanSpeed;
            AirJumps = airJumps;
            AirJumpSpeed = airJumpSpeed;
            JumpGraceSeconds = jumpGraceSeconds;
        }
    }
}

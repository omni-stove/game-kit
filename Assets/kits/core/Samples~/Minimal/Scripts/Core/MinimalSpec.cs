using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Minimal
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class MinimalSpec
    {
        public const float DefaultPlayerRadius = 0.4f;
        public const float DefaultPlayerHeight = 1.8f;
        public const float DefaultMoveSpeed = 5f;
        public const float DefaultJumpSpeed = 6f;
        public const float DefaultGravity = 20f;
        public const int DefaultPlayerMaxHealth = 100;
        public const float DefaultAttackRange = 2.5f;
        public const int DefaultAttackDamage = 25;
        public const float DefaultAttackCooldownSeconds = 0.25f;
        public const float DefaultKillHeight = -10f;
        public const int DefaultFallDamage = 40;
        public const int DefaultTargetMaxHealth = 50;
        public const float DefaultTimeLimitSeconds = 120f;
        public const int DefaultTargetsToWin = 3;
        public const string DefaultTrophyItemId = "6c1d2e3f-4a5b-4c6d-8e7f-90a1b2c3d4e5";
        public const string DefaultTrophyNameKey = "minimal.item.trophy";
        public const int DefaultTrophyMaxStack = 99;

        public static readonly Vector3 DefaultPlayerSpawn = new Vector3(0f, 0.05f, -6f);
        public static readonly Vector3 DefaultFloorHalfExtents = new Vector3(10f, 0.5f, 10f);
        public static readonly Vector3 DefaultTargetHalfExtents = new Vector3(0.5f, 0.75f, 0.5f);
        public static readonly Vector3 DefaultCameraOffset = new Vector3(0f, 7f, -9f);

        public static readonly IReadOnlyList<Vector3> DefaultTargetPositions = Array.AsReadOnly(new[]
        {
            new Vector3(-4f, 0f, 3f),
            new Vector3(0f, 0f, 6f),
            new Vector3(4f, 0f, 3f),
            new Vector3(-7f, 0f, -3f),
            new Vector3(7f, 0f, -3f),
        });

        public static readonly MinimalSpec Default = new MinimalSpec();

        public MinimalSpec(
            float playerRadius = DefaultPlayerRadius,
            float playerHeight = DefaultPlayerHeight,
            float moveSpeed = DefaultMoveSpeed,
            float jumpSpeed = DefaultJumpSpeed,
            float gravity = DefaultGravity,
            int playerMaxHealth = DefaultPlayerMaxHealth,
            Vector3? playerSpawn = null,
            float slopeLimitDegrees = CapsuleMoverSpec.DefaultSlopeLimitDegrees,
            float stepOffset = CapsuleMoverSpec.DefaultStepOffset,
            float skinWidth = CapsuleMoverSpec.DefaultSkinWidth,
            float attackRange = DefaultAttackRange,
            int attackDamage = DefaultAttackDamage,
            float attackCooldownSeconds = DefaultAttackCooldownSeconds,
            float killHeight = DefaultKillHeight,
            int fallDamage = DefaultFallDamage,
            Vector3? floorHalfExtents = null,
            int targetMaxHealth = DefaultTargetMaxHealth,
            Vector3? targetHalfExtents = null,
            IEnumerable<Vector3> targetPositions = null,
            float timeLimitSeconds = DefaultTimeLimitSeconds,
            int targetsToWin = DefaultTargetsToWin,
            string trophyItemId = DefaultTrophyItemId,
            string trophyNameKey = DefaultTrophyNameKey,
            int trophyMaxStack = DefaultTrophyMaxStack,
            Vector3? cameraOffset = null)
        {
            PlayerRadius = SpecGuard.PositiveFinite(playerRadius, nameof(playerRadius));
            PlayerHeight = SpecGuard.PositiveFinite(playerHeight, nameof(playerHeight));
            if (PlayerHeight < PlayerRadius * 2f)
            {
                throw new ArgumentOutOfRangeException(nameof(playerHeight), playerHeight, "playerHeight must be at least twice playerRadius");
            }

            MoveSpeed = SpecGuard.NonNegativeFinite(moveSpeed, nameof(moveSpeed));
            JumpSpeed = SpecGuard.NonNegativeFinite(jumpSpeed, nameof(jumpSpeed));
            Gravity = SpecGuard.PositiveFinite(gravity, nameof(gravity));
            PlayerMaxHealth = SpecGuard.AtLeast(playerMaxHealth, 1, nameof(playerMaxHealth));
            PlayerSpawn = Finite(playerSpawn ?? DefaultPlayerSpawn, nameof(playerSpawn));

            // CapsuleMoverSpec の検査に任せず先に確かめるのは、断るときの引数名を JSON の項目名にそろえるため。
            Mover = new CapsuleMoverSpec(
                SpecGuard.Angle(slopeLimitDegrees, nameof(slopeLimitDegrees)),
                SpecGuard.NonNegativeFinite(stepOffset, nameof(stepOffset)),
                SpecGuard.PositiveFinite(skinWidth, nameof(skinWidth)),
                CapsuleMoverSpec.DefaultLayerMask);

            AttackRange = SpecGuard.PositiveFinite(attackRange, nameof(attackRange));
            AttackDamage = SpecGuard.AtLeast(attackDamage, 1, nameof(attackDamage));
            AttackCooldownSeconds = SpecGuard.NonNegativeFinite(attackCooldownSeconds, nameof(attackCooldownSeconds));
            if (float.IsNaN(killHeight) || float.IsInfinity(killHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(killHeight), killHeight, "killHeight must be finite");
            }

            KillHeight = killHeight;
            if (!(killHeight < PlayerSpawn.Y))
            {
                throw new ArgumentOutOfRangeException(nameof(killHeight), killHeight, "killHeight must be below playerSpawn");
            }

            FallDamage = SpecGuard.NonNegative(fallDamage, nameof(fallDamage));
            FloorHalfExtents = Positive(floorHalfExtents ?? DefaultFloorHalfExtents, nameof(floorHalfExtents));
            TargetMaxHealth = SpecGuard.AtLeast(targetMaxHealth, 1, nameof(targetMaxHealth));
            TargetHalfExtents = Positive(targetHalfExtents ?? DefaultTargetHalfExtents, nameof(targetHalfExtents));

            var positions = new List<Vector3>();
            foreach (var position in targetPositions ?? DefaultTargetPositions)
            {
                positions.Add(Finite(position, nameof(targetPositions)));
            }

            if (positions.Count == 0)
            {
                throw new ArgumentException("targetPositions must list at least one target", nameof(targetPositions));
            }

            TargetPositions = new ReadOnlyCollection<Vector3>(positions);
            TimeLimitSeconds = SpecGuard.PositiveFinite(timeLimitSeconds, nameof(timeLimitSeconds));
            if (targetsToWin < 1 || targetsToWin > positions.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(targetsToWin), targetsToWin, "targetsToWin must be between 1 and the number of targetPositions (" + positions.Count + ")");
            }

            TargetsToWin = targetsToWin;
            TrophyItemId = SpecGuard.LowercaseUuid(trophyItemId, nameof(trophyItemId));
            TrophyNameKey = SpecGuard.NameKey(trophyNameKey);
            TrophyMaxStack = SpecGuard.AtLeast(trophyMaxStack, 1, nameof(trophyMaxStack));
            if (TrophyMaxStack > ItemSpec.MaxStackLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(trophyMaxStack), trophyMaxStack, "trophyMaxStack must be at most " + ItemSpec.MaxStackLimit);
            }

            CameraOffset = Finite(cameraOffset ?? DefaultCameraOffset, nameof(cameraOffset));
        }

        public float PlayerRadius { get; }

        public float PlayerHeight { get; }

        public float MoveSpeed { get; }

        public float JumpSpeed { get; }

        public float Gravity { get; }

        public int PlayerMaxHealth { get; }

        public Vector3 PlayerSpawn { get; }

        public CapsuleMoverSpec Mover { get; }

        public float AttackRange { get; }

        public int AttackDamage { get; }

        public float AttackCooldownSeconds { get; }

        public float KillHeight { get; }

        public int FallDamage { get; }

        public Vector3 FloorHalfExtents { get; }

        public int TargetMaxHealth { get; }

        public Vector3 TargetHalfExtents { get; }

        // 中心でなく底の位置で書かせるのは、的の高さを変えても床に埋まったり浮いたりしないようにするため。
        public IReadOnlyList<Vector3> TargetPositions { get; }

        public float TimeLimitSeconds { get; }

        public int TargetsToWin { get; }

        public string TrophyItemId { get; }

        public string TrophyNameKey { get; }

        public int TrophyMaxStack { get; }

        public Vector3 CameraOffset { get; }

        public Vector3 FloorCenter => new Vector3(0f, -FloorHalfExtents.Y, 0f);

        public Vector3 TargetCenter(int index)
        {
            var position = TargetPositions[index];
            return new Vector3(position.X, position.Y + TargetHalfExtents.Y, position.Z);
        }

        private static Vector3 Finite(Vector3 value, string paramName)
        {
            if (!WorldGeometry.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }

        private static Vector3 Positive(Vector3 value, string paramName)
        {
            Finite(value, paramName);
            if (!(value.X > 0f && value.Y > 0f && value.Z > 0f))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be positive on every axis");
            }

            return value;
        }
    }
}

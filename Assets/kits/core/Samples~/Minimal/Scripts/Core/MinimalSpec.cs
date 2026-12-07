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
        public const int DefaultAttackMaxCharges = 3;
        public const float DefaultAttackChargeSeconds = 1.2f;
        public const string DefaultPlayerFactionId = MinimalFactions.PlayerId;
        public const string DefaultTargetFactionId = MinimalFactions.EnemyId;
        public const string DefaultHitStopStrengthId = HitStopSpec.LightId;
        public const string DefaultBreakHitStopStrengthId = HitStopSpec.HeavyId;
        public const string DefaultRestartSceneId = "minimal.play";

        // 上から見下ろすサンプルでは、これより強く跳ねると当てた的が画面の端まで逃げる。
        public const float DefaultHitCameraPunch = 1.5f;
        public const string DefaultHitScreenPulseId = ScreenEffectSpec.HitId;
        public const float DefaultNoticeSeconds = 1.5f;

        public const string AttackCooldownId = "minimal.attack";

        public static readonly IReadOnlyList<StatModifier> DefaultPlayerModifiers = Array.AsReadOnly(Array.Empty<StatModifier>());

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
            Vector3? cameraOffset = null,
            int attackMaxCharges = DefaultAttackMaxCharges,
            float attackChargeSeconds = DefaultAttackChargeSeconds,
            string playerFactionId = DefaultPlayerFactionId,
            IEnumerable<string> targetFactionIds = null,
            IEnumerable<StatModifier> playerModifiers = null,
            string hitStopStrengthId = DefaultHitStopStrengthId,
            string breakHitStopStrengthId = DefaultBreakHitStopStrengthId,
            string restartSceneId = DefaultRestartSceneId,
            IEnumerable<string> targetCodexIds = null,
            float hitCameraPunch = DefaultHitCameraPunch,
            string hitScreenPulseId = DefaultHitScreenPulseId,
            float noticeSeconds = DefaultNoticeSeconds)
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

            // CooldownSpec の検査に任せず先に確かめるのは、断るときの引数名を JSON の項目名にそろえるため。
            AttackCooldown = new CooldownSpec(
                AttackCooldownId,
                SpecGuard.AtLeast(attackMaxCharges, 1, nameof(attackMaxCharges)),
                SpecGuard.PositiveFinite(attackChargeSeconds, nameof(attackChargeSeconds)),
                AttackCooldownSeconds);

            PlayerFactionId = SpecLists.Id(playerFactionId, nameof(playerFactionId));
            TargetFactionIds = ReadFactionIds(targetFactionIds, positions.Count);
            TargetCodexIds = ReadCodexIds(targetCodexIds, TargetFactionIds);

            Stats = new StatSheetSpec(stats: new[]
            {
                new StatSpec(MinimalStats.MoveSpeedId, MoveSpeed, 0f),
                new StatSpec(MinimalStats.JumpSpeedId, JumpSpeed, 0f),
            });
            PlayerModifiers = ReadModifiers(playerModifiers, Stats);

            HitStopStrengthId = SpecLists.Id(hitStopStrengthId, nameof(hitStopStrengthId));
            BreakHitStopStrengthId = SpecLists.Id(breakHitStopStrengthId, nameof(breakHitStopStrengthId));
            RestartSceneId = SpecLists.Id(restartSceneId, nameof(restartSceneId));
            HitCameraPunch = SpecGuard.NonNegativeFinite(hitCameraPunch, nameof(hitCameraPunch));
            HitScreenPulseId = SpecLists.Id(hitScreenPulseId, nameof(hitScreenPulseId));
            NoticeSeconds = SpecGuard.PositiveFinite(noticeSeconds, nameof(noticeSeconds));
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

        public CooldownSpec AttackCooldown { get; }

        public int AttackMaxCharges => AttackCooldown.MaxCharges;

        public float AttackChargeSeconds => AttackCooldown.ChargeSeconds;

        public string PlayerFactionId { get; }

        // 的ごとの組の一覧にせず並びを targetPositions と合わせるのは、位置だけを書いた今までの JSON をそのまま読めるようにするため。
        public IReadOnlyList<string> TargetFactionIds { get; }

        // 的を倒したときに図鑑へ記録する項目の Id。並びは targetPositions と合わせ、書かなければ陣営の Id を項目にする。
        public IReadOnlyList<string> TargetCodexIds { get; }

        // 基礎の値を別の JSON に持たせないのは、moveSpeed・jumpSpeed と 2 か所に書いて食い違わないようにするため。
        public StatSheetSpec Stats { get; }

        public IReadOnlyList<StatModifier> PlayerModifiers { get; }

        public string HitStopStrengthId { get; }

        public string BreakHitStopStrengthId { get; }

        public string RestartSceneId { get; }

        public float HitCameraPunch { get; }

        public string HitScreenPulseId { get; }

        // 的を倒した・落ちたなどの知らせを画面に残す秒数。
        public float NoticeSeconds { get; }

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

        private static IReadOnlyList<string> ReadFactionIds(IEnumerable<string> targetFactionIds, int targetCount)
        {
            var ids = new List<string>(targetCount);
            if (targetFactionIds == null)
            {
                for (var i = 0; i < targetCount; i++)
                {
                    ids.Add(DefaultTargetFactionId);
                }

                return new ReadOnlyCollection<string>(ids);
            }

            foreach (var id in targetFactionIds)
            {
                ids.Add(SpecLists.Id(id, nameof(targetFactionIds)));
            }

            // 数が違うとどの的がどの陣営かを並びで決められないので、足りない分を既定で埋めずに断る。
            if (ids.Count != targetCount)
            {
                throw new ArgumentException(
                    "targetFactionIds must list one faction for each of the " + targetCount + " targetPositions, but lists " + ids.Count,
                    nameof(targetFactionIds));
            }

            return new ReadOnlyCollection<string>(ids);
        }

        private static IReadOnlyList<string> ReadCodexIds(IEnumerable<string> targetCodexIds, IReadOnlyList<string> factionIds)
        {
            if (targetCodexIds == null)
            {
                return factionIds;
            }

            var ids = new List<string>(factionIds.Count);
            foreach (var id in targetCodexIds)
            {
                ids.Add(SpecLists.Id(id, nameof(targetCodexIds)));
            }

            if (ids.Count != factionIds.Count)
            {
                throw new ArgumentException(
                    "targetCodexIds must list one codex entry for each of the " + factionIds.Count + " targetPositions, but lists " + ids.Count,
                    nameof(targetCodexIds));
            }

            return new ReadOnlyCollection<string>(ids);
        }

        private static IReadOnlyList<StatModifier> ReadModifiers(IEnumerable<StatModifier> playerModifiers, StatSheetSpec stats)
        {
            if (playerModifiers == null)
            {
                return DefaultPlayerModifiers;
            }

            var modifiers = new List<StatModifier>();
            foreach (var modifier in playerModifiers)
            {
                if (modifier == null)
                {
                    throw new ArgumentException("playerModifiers must not contain null", nameof(playerModifiers));
                }

                if (stats.Find(modifier.StatId) == null)
                {
                    throw new ArgumentException(
                        "playerModifiers names the stat '" + modifier.StatId + "'; use " + MinimalStats.MoveSpeedId + " or " + MinimalStats.JumpSpeedId,
                        nameof(playerModifiers));
                }

                // StatSheet は出どころ・ステータス・種類の同じ補正を置き換えるので、書いた片方が黙って消えないよう読み込みで断る。
                foreach (var other in modifiers)
                {
                    if (other.Kind == modifier.Kind
                        && string.Equals(other.StatId, modifier.StatId, StringComparison.Ordinal)
                        && string.Equals(other.SourceId, modifier.SourceId, StringComparison.Ordinal))
                    {
                        throw new ArgumentException(
                            "playerModifiers lists '" + modifier.SourceId + "' " + modifier.Kind + " on " + modifier.StatId + " twice",
                            nameof(playerModifiers));
                    }
                }

                modifiers.Add(modifier);
            }

            return new ReadOnlyCollection<StatModifier>(modifiers);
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

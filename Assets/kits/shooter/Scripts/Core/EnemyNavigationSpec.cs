using System;

namespace Shooter.Core
{
    // NavMesh で歩く敵 (EnemyAgent) が経路を引き直し、詰まりから立て直すときの値。判断 (EnemyBrain) は読まない。
    public sealed class EnemyNavigationSpec
    {
        // 毎フレームの経路の再計算を避けるため、目的地がこれ以上動いたときだけ引き直す。
        public const float DefaultRepathDistance = 0.25f;

        public const float DefaultStuckSeconds = 2f;

        public const float DefaultStuckProgressDistance = 0.5f;

        public const float DefaultStuckGoalChangeDistance = 2f;

        public const float DefaultSidestepRadius = 2f;

        public const float DefaultSidestepMinDistance = 0.75f;

        public const int DefaultSidestepAttempts = 6;

        public const float DefaultSidestepSeconds = 1.5f;

        public const float DefaultWarpLookAhead = 1.5f;

        public const float DefaultOffMeshRetryInterval = 1f;

        public static EnemyNavigationSpec Default { get; } = new EnemyNavigationSpec();

        public EnemyNavigationSpec(
            float repathDistance = DefaultRepathDistance,
            float stuckSeconds = DefaultStuckSeconds,
            float stuckProgressDistance = DefaultStuckProgressDistance,
            float stuckGoalChangeDistance = DefaultStuckGoalChangeDistance,
            float sidestepRadius = DefaultSidestepRadius,
            float sidestepMinDistance = DefaultSidestepMinDistance,
            int sidestepAttempts = DefaultSidestepAttempts,
            float sidestepSeconds = DefaultSidestepSeconds,
            float warpLookAhead = DefaultWarpLookAhead,
            float offMeshRetryInterval = DefaultOffMeshRetryInterval)
        {
            RequireNonNegative(repathDistance, nameof(repathDistance));
            RequirePositive(stuckSeconds, nameof(stuckSeconds));
            RequirePositive(stuckProgressDistance, nameof(stuckProgressDistance));
            RequirePositive(stuckGoalChangeDistance, nameof(stuckGoalChangeDistance));
            RequirePositive(sidestepRadius, nameof(sidestepRadius));
            RequireNonNegative(sidestepMinDistance, nameof(sidestepMinDistance));
            if (sidestepMinDistance > sidestepRadius)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(sidestepMinDistance), sidestepMinDistance, "sidestepMinDistance must not exceed sidestepRadius");
            }

            if (sidestepAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sidestepAttempts), sidestepAttempts, "sidestepAttempts must be at least 1");
            }

            RequirePositive(sidestepSeconds, nameof(sidestepSeconds));
            RequireNonNegative(warpLookAhead, nameof(warpLookAhead));
            RequirePositive(offMeshRetryInterval, nameof(offMeshRetryInterval));

            RepathDistance = repathDistance;
            StuckSeconds = stuckSeconds;
            StuckProgressDistance = stuckProgressDistance;
            StuckGoalChangeDistance = stuckGoalChangeDistance;
            SidestepRadius = sidestepRadius;
            SidestepMinDistance = sidestepMinDistance;
            SidestepAttempts = sidestepAttempts;
            SidestepSeconds = sidestepSeconds;
            WarpLookAhead = warpLookAhead;
            OffMeshRetryInterval = offMeshRetryInterval;
        }

        public float RepathDistance { get; }

        public float StuckSeconds { get; }

        public float StuckProgressDistance { get; }

        public float StuckGoalChangeDistance { get; }

        public float SidestepRadius { get; }

        public float SidestepMinDistance { get; }

        public int SidestepAttempts { get; }

        public float SidestepSeconds { get; }

        public float WarpLookAhead { get; }

        public float OffMeshRetryInterval { get; }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be positive and finite");
            }
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be non-negative and finite");
            }
        }
    }
}

using System;

namespace GameKit.Core
{
    public sealed class LockOnSettings
    {
        public const float DefaultLockOnSeconds = 1f;

        public const float DefaultConeDegrees = 10f;

        // 候補を集める側が既に距離で絞っていることが多いので、既定では距離で外さない。
        public const float DefaultRange = float.PositiveInfinity;

        public LockOnSettings(float lockOnSeconds = DefaultLockOnSeconds, float coneDegrees = DefaultConeDegrees, float range = DefaultRange)
        {
            LockOnSeconds = SpecGuard.NonNegativeFinite(lockOnSeconds, nameof(lockOnSeconds));
            ConeDegrees = SpecGuard.PositiveAngle(coneDegrees, nameof(coneDegrees));
            if (!(range > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(range), range, "range must be positive (infinity means no limit)");
            }

            Range = range;
        }

        public float LockOnSeconds { get; }

        public float ConeDegrees { get; }

        public float Range { get; }
    }
}

using System;

namespace Shooter.Core
{
    public sealed class TutorialStepsSpec
    {
        public const float DefaultMoveMeters = 3f;

        public const float DefaultAimSeconds = 0.5f;

        public const int DefaultHitsRequired = 3;

        // 1 回の観測でこれより長く動いたら、歩いたのではなく位置を移された (出現し直した) と見なして数えない。
        // ダッシュ (8m/s) で 10fps まで落ちても 0.8m なので、歩きを捨てることはない。
        public const float DefaultTeleportMeters = 2f;

        public const float DefaultCompletedDisplaySeconds = 4f;

        public TutorialStepsSpec(
            float moveMeters = DefaultMoveMeters,
            float aimSeconds = DefaultAimSeconds,
            int hitsRequired = DefaultHitsRequired,
            float teleportMeters = DefaultTeleportMeters,
            float completedDisplaySeconds = DefaultCompletedDisplaySeconds)
        {
            if (!(moveMeters > 0f) || float.IsInfinity(moveMeters))
            {
                throw new ArgumentOutOfRangeException(nameof(moveMeters), moveMeters, "moveMeters must be a positive finite number");
            }

            if (!(aimSeconds >= 0f) || float.IsInfinity(aimSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(aimSeconds), aimSeconds, "aimSeconds must be a non-negative finite number");
            }

            if (hitsRequired < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(hitsRequired), hitsRequired, "hitsRequired must be at least 1");
            }

            if (!(teleportMeters > 0f) || float.IsInfinity(teleportMeters))
            {
                throw new ArgumentOutOfRangeException(nameof(teleportMeters), teleportMeters, "teleportMeters must be a positive finite number");
            }

            if (!(completedDisplaySeconds >= 0f) || float.IsInfinity(completedDisplaySeconds))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(completedDisplaySeconds), completedDisplaySeconds, "completedDisplaySeconds must be a non-negative finite number");
            }

            MoveMeters = moveMeters;
            AimSeconds = aimSeconds;
            HitsRequired = hitsRequired;
            TeleportMeters = teleportMeters;
            CompletedDisplaySeconds = completedDisplaySeconds;
        }

        public static TutorialStepsSpec Default { get; } = new TutorialStepsSpec();

        public float MoveMeters { get; }

        public float AimSeconds { get; }

        public int HitsRequired { get; }

        public float TeleportMeters { get; }

        public float CompletedDisplaySeconds { get; }
    }
}

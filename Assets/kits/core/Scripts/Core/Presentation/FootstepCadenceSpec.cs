using System;

namespace GameKit.Core.Surfaces
{
    public sealed class FootstepCadenceSpec
    {
        public const float DefaultWalkStride = 2.2f;

        // 歩幅を速さの比ほどは伸ばさず、ダッシュの足音の間隔を歩きより短くする。
        public const float DefaultSprintStride = 2.6f;

        public const float DefaultCrouchStride = 1.5f;

        public const float DefaultWalkVolume = 0.6f;
        public const float DefaultSprintVolume = 0.85f;
        public const float DefaultCrouchVolume = 0.2f;

        // 坂を下るときなどの接地の揺れ (1 フレームぶんの重力程度) を着地にしないための値で、
        // 1.2m のジャンプの着地 (約 7 m/s) より十分小さい。
        public const float DefaultMinLandingFallSpeed = 2.5f;

        public const float DefaultHardLandingFallSpeed = 12f;

        public const float DefaultMinLandingVolume = 0.35f;

        // これより遅い動きは補間の揺れとみなし、歩いていることにしない。
        public const float DefaultStillSpeed = 0.1f;

        // 高所からの落下 (約 45 m/s) が 0.1 秒の引っかかりで動く距離より大きくしてある。
        // 速さ (距離 ÷ フレームの秒数) で判定しないのは、ネット対戦の自分のキャラが tick (1/60 秒) ぶんの移動を 1 フレームでまとめて行い、
        // フレームレートが高いほど計算上の速さが大きくなるため。
        public const float DefaultTeleportDistance = 5f;

        // 0 から始めず途中から始めるのは、歩き出してすぐ最初の足音が鳴るようにするため。
        public const float DefaultFirstStepProgress = 0.5f;

        // ネット対戦の自分のキャラは tick ごとにしか動かず、tick の進まないフレームは動きが 0 になるので、1 フレーム止まっただけでは戻さない。
        public const float DefaultStopSeconds = 0.15f;

        // 補間の揺れで歩きの速さを少し超えてもダッシュにしないための余裕。
        public const float DefaultSprintSpeedRatio = 1.1f;

        public static FootstepCadenceSpec Default { get; } = new FootstepCadenceSpec();

        public FootstepCadenceSpec(
            float walkStride = DefaultWalkStride,
            float sprintStride = DefaultSprintStride,
            float crouchStride = DefaultCrouchStride,
            float walkVolume = DefaultWalkVolume,
            float sprintVolume = DefaultSprintVolume,
            float crouchVolume = DefaultCrouchVolume,
            float minLandingFallSpeed = DefaultMinLandingFallSpeed,
            float hardLandingFallSpeed = DefaultHardLandingFallSpeed,
            float minLandingVolume = DefaultMinLandingVolume,
            float stillSpeed = DefaultStillSpeed,
            float teleportDistance = DefaultTeleportDistance,
            float firstStepProgress = DefaultFirstStepProgress,
            float stopSeconds = DefaultStopSeconds,
            float sprintSpeedRatio = DefaultSprintSpeedRatio)
        {
            WalkStride = SpecGuard.PositiveFinite(walkStride, nameof(walkStride));
            SprintStride = SpecGuard.PositiveFinite(sprintStride, nameof(sprintStride));
            CrouchStride = SpecGuard.PositiveFinite(crouchStride, nameof(crouchStride));
            WalkVolume = SpecGuard.Fraction(walkVolume, nameof(walkVolume));
            SprintVolume = SpecGuard.Fraction(sprintVolume, nameof(sprintVolume));
            CrouchVolume = SpecGuard.Fraction(crouchVolume, nameof(crouchVolume));
            MinLandingFallSpeed = SpecGuard.PositiveFinite(minLandingFallSpeed, nameof(minLandingFallSpeed));
            HardLandingFallSpeed = SpecGuard.PositiveFinite(hardLandingFallSpeed, nameof(hardLandingFallSpeed));
            if (!(hardLandingFallSpeed > minLandingFallSpeed))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(hardLandingFallSpeed),
                    hardLandingFallSpeed,
                    nameof(hardLandingFallSpeed) + " must be greater than " + nameof(minLandingFallSpeed));
            }

            MinLandingVolume = SpecGuard.Fraction(minLandingVolume, nameof(minLandingVolume));
            StillSpeed = SpecGuard.PositiveFinite(stillSpeed, nameof(stillSpeed));
            TeleportDistance = SpecGuard.PositiveFinite(teleportDistance, nameof(teleportDistance));
            FirstStepProgress = SpecGuard.Fraction(firstStepProgress, nameof(firstStepProgress));
            StopSeconds = SpecGuard.NonNegativeFinite(stopSeconds, nameof(stopSeconds));
            SprintSpeedRatio = SpecGuard.PositiveFinite(sprintSpeedRatio, nameof(sprintSpeedRatio));
        }

        public float WalkStride { get; }
        public float SprintStride { get; }
        public float CrouchStride { get; }
        public float WalkVolume { get; }
        public float SprintVolume { get; }
        public float CrouchVolume { get; }
        public float MinLandingFallSpeed { get; }
        public float HardLandingFallSpeed { get; }
        public float MinLandingVolume { get; }
        public float StillSpeed { get; }
        public float TeleportDistance { get; }
        public float FirstStepProgress { get; }
        public float StopSeconds { get; }
        public float SprintSpeedRatio { get; }
    }
}

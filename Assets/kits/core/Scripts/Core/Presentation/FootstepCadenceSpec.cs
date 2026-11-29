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
            float minLandingVolume = DefaultMinLandingVolume)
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
    }
}

using System;
using GameKit.Core.Surfaces;

namespace Shooter.Core
{
    public sealed class StealthNoiseSpec
    {
        // 歩き (足音の大きさ 0.6) で 7 m、しゃがみ (0.2) で 2.4 m。しゃがめば見張りの真後ろを抜けられる。
        public const float DefaultFootstepNoiseRadius = 12f;

        public StealthNoiseSpec(
            float footstepNoiseRadius = DefaultFootstepNoiseRadius,
            float walkStride = FootstepCadenceSpec.DefaultWalkStride,
            float sprintStride = FootstepCadenceSpec.DefaultSprintStride,
            float crouchStride = FootstepCadenceSpec.DefaultCrouchStride,
            float walkVolume = FootstepCadenceSpec.DefaultWalkVolume,
            float sprintVolume = FootstepCadenceSpec.DefaultSprintVolume,
            float crouchVolume = FootstepCadenceSpec.DefaultCrouchVolume,
            float minLandingFallSpeed = FootstepCadenceSpec.DefaultMinLandingFallSpeed,
            float hardLandingFallSpeed = FootstepCadenceSpec.DefaultHardLandingFallSpeed,
            float minLandingVolume = FootstepCadenceSpec.DefaultMinLandingVolume)
        {
            if (!(footstepNoiseRadius >= 0f) || float.IsInfinity(footstepNoiseRadius))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(footstepNoiseRadius), footstepNoiseRadius, nameof(footstepNoiseRadius) + " must not be negative and must be finite");
            }

            FootstepNoiseRadius = footstepNoiseRadius;

            // 歩幅・音量・着地の値の範囲は FootstepCadenceSpec が決めるので、ここで同じ検査を書き写さずに作って断らせる。
            Cadence = new FootstepCadenceSpec(
                walkStride, sprintStride, crouchStride, walkVolume, sprintVolume, crouchVolume, minLandingFallSpeed, hardLandingFallSpeed, minLandingVolume);
        }

        public static StealthNoiseSpec Default { get; } = new StealthNoiseSpec();

        public float FootstepNoiseRadius { get; }

        public FootstepCadenceSpec Cadence { get; }

        public float WalkStride => Cadence.WalkStride;
        public float SprintStride => Cadence.SprintStride;
        public float CrouchStride => Cadence.CrouchStride;
        public float WalkVolume => Cadence.WalkVolume;
        public float SprintVolume => Cadence.SprintVolume;
        public float CrouchVolume => Cadence.CrouchVolume;
        public float MinLandingFallSpeed => Cadence.MinLandingFallSpeed;
        public float HardLandingFallSpeed => Cadence.HardLandingFallSpeed;
        public float MinLandingVolume => Cadence.MinLandingVolume;

        public FootstepCadence CreateCadence()
        {
            return new FootstepCadence(Cadence);
        }
    }
}

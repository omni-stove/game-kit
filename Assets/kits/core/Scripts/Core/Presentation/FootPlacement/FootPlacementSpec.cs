using System;

namespace GameKit.Core
{
    public sealed class FootPlacementSpec
    {
        // CharacterController の stepOffset ほどの段 (0.3m) に 0.1 秒で 7 割ほど追い付く速さ。
        public const float DefaultHeightFollowSpeed = 12f;

        // 段の跳びより十分大きく、テレポートや高い所からの着地の落差より小さい。
        public const float DefaultSnapHeightDifference = 1f;

        public const float DefaultRaycastUp = 0.5f;
        public const float DefaultRaycastDown = 0.5f;
        public const float DefaultFootHeight = 0.08f;
        public const float DefaultMaxPelvisDrop = 0.4f;
        public const float DefaultMaxFootTiltDegrees = 30f;
        public const float DefaultWeightBlendSpeed = 8f;
        public const float DefaultIkCullDistance = 25f;

        // 90 度では斜面で足の裏の厚みを高さに直す割り算が 0 で割ることになる。
        private const float _tiltLimitDegrees = 90f;

        public static FootPlacementSpec Default { get; } = new FootPlacementSpec();

        public FootPlacementSpec(
            float heightFollowSpeed = DefaultHeightFollowSpeed,
            float snapHeightDifference = DefaultSnapHeightDifference,
            float raycastUp = DefaultRaycastUp,
            float raycastDown = DefaultRaycastDown,
            float footHeight = DefaultFootHeight,
            float maxPelvisDrop = DefaultMaxPelvisDrop,
            float maxFootTiltDegrees = DefaultMaxFootTiltDegrees,
            float weightBlendSpeed = DefaultWeightBlendSpeed,
            float ikCullDistance = DefaultIkCullDistance)
        {
            HeightFollowSpeed = SpecGuard.PositiveFinite(heightFollowSpeed, nameof(heightFollowSpeed));
            SnapHeightDifference = SpecGuard.PositiveFinite(snapHeightDifference, nameof(snapHeightDifference));
            RaycastUp = SpecGuard.NonNegativeFinite(raycastUp, nameof(raycastUp));
            RaycastDown = SpecGuard.PositiveFinite(raycastDown, nameof(raycastDown));
            FootHeight = SpecGuard.NonNegativeFinite(footHeight, nameof(footHeight));
            MaxPelvisDrop = SpecGuard.NonNegativeFinite(maxPelvisDrop, nameof(maxPelvisDrop));
            MaxFootTiltDegrees = SpecGuard.Angle(maxFootTiltDegrees, nameof(maxFootTiltDegrees));
            if (!(maxFootTiltDegrees < _tiltLimitDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxFootTiltDegrees),
                    maxFootTiltDegrees,
                    nameof(maxFootTiltDegrees) + " must be below 90");
            }

            WeightBlendSpeed = SpecGuard.PositiveFinite(weightBlendSpeed, nameof(weightBlendSpeed));
            IkCullDistance = SpecGuard.PositiveFinite(ikCullDistance, nameof(ikCullDistance));
        }

        public float HeightFollowSpeed { get; }

        public float SnapHeightDifference { get; }

        public float RaycastUp { get; }

        public float RaycastDown { get; }

        public float FootHeight { get; }

        public float MaxPelvisDrop { get; }

        public float MaxFootTiltDegrees { get; }

        public float WeightBlendSpeed { get; }

        public float IkCullDistance { get; }

        public float RaycastLength => RaycastUp + RaycastDown;

        public bool SolvesAt(float cameraDistance)
        {
            return SpecGuard.NonNegativeFinite(cameraDistance, nameof(cameraDistance)) <= IkCullDistance;
        }
    }
}

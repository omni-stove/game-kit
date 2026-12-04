using System;

namespace GameKit.Core
{
    public sealed class ChainIkSpec
    {
        // 腕や尻尾ほどの 3〜6 本の鎖なら、届く目標へは数回の反復で許容誤差の内に入る。
        public const int DefaultIterations = 10;

        public const float DefaultTolerance = 0.001f;

        public const float DefaultPoleWeight = 1f;

        // 足の接地 (FootPlacementSpec) と同じ速さにして、同じキャラの IK どうしで入り切りの間を揃える。
        public const float DefaultWeightBlendSpeed = 8f;

        private const int _minIterations = 1;

        public static ChainIkSpec Default { get; } = new ChainIkSpec();

        public ChainIkSpec(
            int iterations = DefaultIterations,
            float tolerance = DefaultTolerance,
            float poleWeight = DefaultPoleWeight,
            float weightBlendSpeed = DefaultWeightBlendSpeed)
        {
            Iterations = SpecGuard.AtLeast(iterations, _minIterations, nameof(iterations));
            Tolerance = SpecGuard.PositiveFinite(tolerance, nameof(tolerance));
            PoleWeight = SpecGuard.Fraction(poleWeight, nameof(poleWeight));
            WeightBlendSpeed = SpecGuard.PositiveFinite(weightBlendSpeed, nameof(weightBlendSpeed));
        }

        public int Iterations { get; }

        public float Tolerance { get; }

        public float PoleWeight { get; }

        public float WeightBlendSpeed { get; }

        public float StepWeight(float current, float goal, float deltaSeconds)
        {
            SpecGuard.Fraction(current, nameof(current));
            SpecGuard.Fraction(goal, nameof(goal));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            var step = WeightBlendSpeed * deltaSeconds;
            return current < goal ? Math.Min(goal, current + step) : Math.Max(goal, current - step);
        }
    }
}

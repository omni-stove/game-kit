namespace GameKit.Core
{
    public sealed class ChainIkSpec
    {
        // 腕や尻尾ほどの 3〜6 本の鎖なら、届く目標へは数回の反復で許容誤差の内に入る。
        public const int DefaultIterations = 10;

        public const float DefaultTolerance = 0.001f;

        public const float DefaultPoleWeight = 1f;

        private const int _minIterations = 1;

        public static ChainIkSpec Default { get; } = new ChainIkSpec();

        public ChainIkSpec(
            int iterations = DefaultIterations,
            float tolerance = DefaultTolerance,
            float poleWeight = DefaultPoleWeight)
        {
            Iterations = SpecGuard.AtLeast(iterations, _minIterations, nameof(iterations));
            Tolerance = SpecGuard.PositiveFinite(tolerance, nameof(tolerance));
            PoleWeight = SpecGuard.Fraction(poleWeight, nameof(poleWeight));
        }

        public int Iterations { get; }

        public float Tolerance { get; }

        public float PoleWeight { get; }
    }
}

namespace GameKit.Core
{
    public sealed class StepHeightSpec
    {
        public const float DefaultFrequency = 9f;
        public const float DefaultMaxLag = 0.22f;

        // これより離れたら追わずに合わせる。テレポートや落下を、段差として追いかけない。
        public const float DefaultSnapDistance = 1f;

        // 長いフレームで 1 歩に積むと行き過ぎて揺れ戻るので、1 歩の時間を区切る。
        public const float DefaultMaxStepSeconds = 0.05f;

        public static StepHeightSpec Default { get; } = new StepHeightSpec();

        public StepHeightSpec(
            float frequency = DefaultFrequency,
            float maxLag = DefaultMaxLag,
            float snapDistance = DefaultSnapDistance,
            float maxStepSeconds = DefaultMaxStepSeconds)
        {
            Frequency = SpecGuard.PositiveFinite(frequency, nameof(frequency));
            MaxLag = SpecGuard.NonNegativeFinite(maxLag, nameof(maxLag));
            SnapDistance = SpecGuard.PositiveFinite(snapDistance, nameof(snapDistance));
            MaxStepSeconds = SpecGuard.PositiveFinite(maxStepSeconds, nameof(maxStepSeconds));
        }

        public float Frequency { get; }

        public float MaxLag { get; }

        public float SnapDistance { get; }

        public float MaxStepSeconds { get; }
    }
}

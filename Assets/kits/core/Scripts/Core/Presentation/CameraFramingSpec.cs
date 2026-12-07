namespace GameKit.Core
{
    // 自分の後ろから自分と対象をまとめて画面に収めるカメラの置き方。既定値は arena の 2 機を収めるカメラの値。
    public sealed class CameraFramingSpec
    {
        public const float DefaultDistance = 7f;
        public const float DefaultHeight = 3f;
        public const float DefaultFitMargin = 0.8f;
        public const float DefaultPullStep = 0.25f;
        public const int DefaultMaxPullSteps = 64;
        public const float DefaultTargetHeight = 2f;

        public CameraFramingSpec(
            float distance = DefaultDistance,
            float height = DefaultHeight,
            float fitMargin = DefaultFitMargin,
            float pullStep = DefaultPullStep,
            int maxPullSteps = DefaultMaxPullSteps,
            float targetHeight = DefaultTargetHeight)
        {
            Distance = SpecGuard.PositiveFinite(distance, nameof(distance));
            Height = SpecGuard.NonNegativeFinite(height, nameof(height));
            FitMargin = SpecGuard.Fraction(SpecGuard.PositiveFinite(fitMargin, nameof(fitMargin)), nameof(fitMargin));
            PullStep = SpecGuard.NonNegativeFinite(pullStep, nameof(pullStep));
            MaxPullSteps = SpecGuard.NonNegative(maxPullSteps, nameof(maxPullSteps));
            TargetHeight = SpecGuard.NonNegativeFinite(targetHeight, nameof(targetHeight));
        }

        public static CameraFramingSpec Default { get; } = new CameraFramingSpec();

        // 引かずに済むときの、自分から後ろへの水平の距離。
        public float Distance { get; }

        // 引かずに済むときの、自分の足元からカメラまでの高さ。
        public float Height { get; }

        // 画面の半分の幅と高さのうち、点を収める内側の割合。1 なら画面の端まで使う。
        public float FitMargin { get; }

        // 1 段引くごとに Distance と Height へ掛ける倍率の増え幅。0 なら引かない。
        public float PullStep { get; }

        // 引く段の上限。ここまで引いても収まらなければ、最後の段の置き場所を使う。
        public int MaxPullSteps { get; }

        // 自分と対象の足元から、頭として一緒に収める高さ。
        public float TargetHeight { get; }
    }
}

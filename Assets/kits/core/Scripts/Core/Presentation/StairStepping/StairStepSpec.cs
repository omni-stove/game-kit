using System;

namespace GameKit.Core
{
    public sealed class StairStepSpec
    {
        // 平地の歩きで踵が地面をこする程度の高さでは浮いたことにしない。
        public const float DefaultLiftHeight = 0.04f;

        public const int DefaultProbeCount = 9;

        public const float DefaultProbeSpacing = 0.05f;

        // 30 度の坂でも測る点どうしの高さの差 (約 0.029m) では縁にせず、低い蹴上げ (0.1m 前後) は縁にする。
        public const float DefaultEdgeHeight = 0.05f;

        // 踏面に母指球まで載る程度の余裕。
        public const float DefaultEdgeMargin = 0.08f;

        public const float DefaultMaxStrideScale = 1.3f;

        public const float DefaultArcClearance = 0.05f;

        public static StairStepSpec Default { get; } = new StairStepSpec();

        public StairStepSpec(
            float liftHeight = DefaultLiftHeight,
            int probeCount = DefaultProbeCount,
            float probeSpacing = DefaultProbeSpacing,
            float edgeHeight = DefaultEdgeHeight,
            float edgeMargin = DefaultEdgeMargin,
            float maxStrideScale = DefaultMaxStrideScale,
            float arcClearance = DefaultArcClearance)
        {
            LiftHeight = SpecGuard.PositiveFinite(liftHeight, nameof(liftHeight));

            // 縁は 2 点の高さの差でしか見つからない。
            ProbeCount = SpecGuard.AtLeast(probeCount, 2, nameof(probeCount));
            ProbeSpacing = SpecGuard.PositiveFinite(probeSpacing, nameof(probeSpacing));
            EdgeHeight = SpecGuard.PositiveFinite(edgeHeight, nameof(edgeHeight));
            EdgeMargin = SpecGuard.NonNegativeFinite(edgeMargin, nameof(edgeMargin));
            if (!(maxStrideScale >= 1f) || float.IsInfinity(maxStrideScale))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxStrideScale), maxStrideScale, nameof(maxStrideScale) + " must be finite and at least 1");
            }

            MaxStrideScale = maxStrideScale;

            // 余裕が 0 だと、同じ高さの間の弧が平らになり頂点が決まらない。
            ArcClearance = SpecGuard.PositiveFinite(arcClearance, nameof(arcClearance));
        }

        // アニメーション上の足の高さ (足の接地の高さから測る m) がこれを超えたら浮いた、これ以下に戻ったら着いたとみなす。
        public float LiftHeight { get; }

        // 予測した着地点を中心に、進む向きの前後へ並べて地面の高さを測る点の数。
        public int ProbeCount { get; }

        // 測る点どうしの間隔 (m)。
        public float ProbeSpacing { get; }

        // 隣り合う測る点の高さの差がこれ以上なら、その間を段の縁とみなす (m)。
        public float EdgeHeight { get; }

        // 着地点が縁からこれより近ければ踏面の中央へ寄せる (m)。
        public float EdgeMargin { get; }

        // 歩幅を伸ばす比の上限。縮める比の下限はこの逆数。
        public float MaxStrideScale { get; }

        // 遊脚の弧の頂点が、上げた位置と着地点の高い方より上に空ける高さ (m)。
        public float ArcClearance { get; }
    }
}

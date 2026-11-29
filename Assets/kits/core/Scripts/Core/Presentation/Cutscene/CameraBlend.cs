using System;

namespace GameKit.Core
{
    // 前のショットの終わりの姿勢から、このショットの姿勢へ、このショットの頭の Seconds の間に移る。
    public sealed class CameraBlend
    {
        public const float DefaultSeconds = 0.5f;

        public static CameraBlend Cut { get; } = new CameraBlend(CameraBlendKind.Cut, 0f);

        public CameraBlend(CameraBlendKind kind, float seconds)
        {
            Kind = SpecGuard.Defined(kind, nameof(kind));
            if (kind == CameraBlendKind.Cut)
            {
                // 切り替えに秒数を書くのは補間するつもりの書き間違いなので、黙って捨てずに断る。
                if (seconds != 0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(seconds), seconds, nameof(seconds) + " must be 0 for Cut");
                }
            }
            else
            {
                SpecGuard.PositiveFinite(seconds, nameof(seconds));
            }

            Seconds = seconds;
        }

        public CameraBlendKind Kind { get; }

        public float Seconds { get; }

        // 0 から 1 のブレンドの進み具合を、前のショットからこのショットへの重みに変える。
        public float Weight(float progress)
        {
            var t = Math.Max(0f, Math.Min(1f, progress));
            switch (Kind)
            {
                case CameraBlendKind.Linear:
                    return t;
                case CameraBlendKind.EaseInOut:
                    return t * t * (3f - (2f * t));
                default:
                    return 1f;
            }
        }
    }
}

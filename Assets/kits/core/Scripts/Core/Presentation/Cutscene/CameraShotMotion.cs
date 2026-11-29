using System;

namespace GameKit.Core
{
    public sealed class CameraShotMotion
    {
        public const float DefaultAmount = 0f;

        public static CameraShotMotion Hold { get; } = new CameraShotMotion(CameraShotMotionKind.Hold);

        public CameraShotMotion(CameraShotMotionKind kind, float amount = DefaultAmount)
        {
            Kind = SpecGuard.Defined(kind, nameof(kind));
            if (float.IsNaN(amount) || float.IsInfinity(amount))
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, nameof(amount) + " must be finite");
            }

            // 止めたつもりで量を書き残すと、動きの種類の書き間違いに気付けないので断る。
            if (kind == CameraShotMotionKind.Hold && amount != 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, nameof(amount) + " must be 0 for Hold");
            }

            Amount = amount;
        }

        public CameraShotMotionKind Kind { get; }

        // ショット全体で動く量。ショットの進み具合に比例して進め、終わりで全量になる。
        public float Amount { get; }
    }
}

using System;

namespace Shmup.Core
{
    // フレームの経過時間を固定の刻みの回数に直す。弾幕の形がフレームの速さで変わらないよう、弾も弾幕も固定の刻みで進めるため。
    public sealed class FixedClock
    {
        public const int DefaultMaxStepsPerAdvance = 5;

        private const double _tolerance = 1e-6;

        private double _pending;

        public FixedClock(float stepSeconds = BulletPool.DefaultStepSeconds, int maxStepsPerAdvance = DefaultMaxStepsPerAdvance)
        {
            if (!(stepSeconds > 0f) || float.IsInfinity(stepSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds), stepSeconds, "stepSeconds must be positive and finite");
            }

            if (maxStepsPerAdvance < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStepsPerAdvance), maxStepsPerAdvance, "maxStepsPerAdvance must be at least 1");
            }

            StepSeconds = stepSeconds;
            MaxStepsPerAdvance = maxStepsPerAdvance;
        }

        public float StepSeconds { get; }

        public int MaxStepsPerAdvance { get; }

        // 回すべき刻みの数を返す。止まったフレームの後に刻みを溜め込んで追いつけなくならないよう、1 回に返す数を上限で切り、切った分は捨てる。
        public int Advance(double elapsedSeconds)
        {
            if (!(elapsedSeconds >= 0d) || double.IsInfinity(elapsedSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds), elapsedSeconds, "elapsedSeconds must be a non-negative finite number");
            }

            _pending += elapsedSeconds;

            // 刻みは float なので、double の 1/60 秒は float の 1/60 秒にわずかに届かない。その差で刻みを 1 つ取りこぼさないよう、少しだけ許す。
            var due = Math.Floor((_pending / StepSeconds) + _tolerance);
            if (due > MaxStepsPerAdvance)
            {
                _pending = 0d;
                return MaxStepsPerAdvance;
            }

            var steps = (int)due;
            _pending = Math.Max(0d, _pending - (steps * (double)StepSeconds));
            return steps;
        }
    }
}

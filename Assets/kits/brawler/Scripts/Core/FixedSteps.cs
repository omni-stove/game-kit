using System;

namespace Brawler.Core
{
    // 描画のフレームの長さはまちまちなので、たまった時間から Game.Step を何回呼ぶかを決める。
    // 1 フレームで回す数に上限を置くのは、止まった後の長いフレームで追いつこうとして、さらに重くなり続けるのを防ぐため。
    public sealed class FixedSteps
    {
        public const int DefaultMaxStepsPerFrame = 5;

        private const float _tolerance = 1e-3f;

        private float _pending;

        public FixedSteps(float stepSeconds, int maxStepsPerFrame = DefaultMaxStepsPerFrame)
        {
            if (!(stepSeconds > 0f) || float.IsInfinity(stepSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds), stepSeconds, nameof(stepSeconds) + " must be positive and finite");
            }

            if (maxStepsPerFrame < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStepsPerFrame), maxStepsPerFrame, nameof(maxStepsPerFrame) + " must be at least 1");
            }

            StepSeconds = stepSeconds;
            MaxStepsPerFrame = maxStepsPerFrame;
        }

        public float StepSeconds { get; }

        public int MaxStepsPerFrame { get; }

        // まだ刻みにならず次のフレームへ持ち越した時間。
        public float Pending => _pending;

        // 上限で回しきれなかった分は捨てる。持ち越すと、重いフレームが続く間ずっと上限まで回し続けるため。
        public int Take(float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || deltaSeconds <= 0f)
            {
                return 0;
            }

            _pending += float.IsInfinity(deltaSeconds) ? StepSeconds * MaxStepsPerFrame : deltaSeconds;
            // 60 分の 1 秒のフレームが 60 分の 1 秒の刻みにわずかに足りず、刻みが 1 フレームずつ遅れるのを防ぐため、少しの誤差は刻みに数える。
            var steps = (int)Math.Floor((_pending / StepSeconds) + _tolerance);
            if (steps >= MaxStepsPerFrame)
            {
                _pending = 0f;
                return MaxStepsPerFrame;
            }

            _pending = Math.Max(0f, _pending - (steps * StepSeconds));
            return steps;
        }

        public void Reset()
        {
            _pending = 0f;
        }
    }
}

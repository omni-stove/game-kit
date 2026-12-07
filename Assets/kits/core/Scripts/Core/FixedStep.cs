using System;

namespace GameKit.Core
{
    // 描画の間隔を固定の刻みの数に直す。端数は次のフレームへ持ち越す。
    public sealed class FixedStep
    {
        private double _carried;

        public FixedStep(int stepsPerSecond, int maxStepsPerFrame)
        {
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
        }

        public int StepsPerSecond { get; }

        public int MaxStepsPerFrame { get; }

        public double StepSeconds => 1.0 / StepsPerSecond;

        // 秒を刻みの数に切り上げる。0 秒でも 1 刻みは待たせ、同じ刻みのうちに終わったことにしない。
        // float の秒に刻みの数を掛けた丸めの誤差で、ちょうどの秒が 1 刻み長くならないよう、わずかに引いてから切り上げる。
        public static int TicksFor(double seconds, int stepsPerSecond)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be a non-negative finite number");
            }

            SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            var ticks = Math.Ceiling((seconds * stepsPerSecond) - 1e-6);
            return ticks >= int.MaxValue ? int.MaxValue : Math.Max(1, (int)ticks);
        }

        // 上限を超えた分は捨てる。持ち越すと、重いフレームの後に刻みが溜まり続けて追いつけなくなる。
        public int Advance(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be a non-negative finite number");
            }

            // 割り切れるはずの秒数が浮動小数の誤差で 1 刻み足りなくならないよう、刻みのわずかな割合を足して数える。
            var total = (_carried + seconds) * StepsPerSecond;
            var steps = (int)Math.Floor(Math.Min(total + 1e-6, int.MaxValue));
            if (steps > MaxStepsPerFrame)
            {
                _carried = 0.0;
                return MaxStepsPerFrame;
            }

            _carried = Math.Max(total - steps, 0.0) / StepsPerSecond;
            return steps;
        }

        public void Reset()
        {
            _carried = 0.0;
        }
    }
}

using System;

namespace GameKit.Core
{
    // 描画の 1 フレームを固定の刻みに分けて 1 刻みの処理を呼ぶ。可変の秒で進めると、動く距離や制限時間がフレームレートで変わるため。
    // 入力の型と 1 刻みの処理を外から受けるのは、キットごとに違う入力の組と Game を同じ数え方と同じ押下の持ち越しで進めるため。
    public sealed class FrameClock<TInput>
    {
        private readonly FixedStep _steps;
        private readonly ButtonLatch _presses = new ButtonLatch();
        private readonly Func<TInput, int, TInput> _withPresses;
        private readonly Func<bool> _canStep;
        private readonly Action<TInput> _step;

        public FrameClock(int stepsPerSecond, int maxStepsPerFrame, Func<TInput, int, TInput> withPresses, Func<bool> canStep, Action<TInput> step)
        {
            _steps = new FixedStep(stepsPerSecond, maxStepsPerFrame);
            _withPresses = withPresses ?? throw new ArgumentNullException(nameof(withPresses));
            _canStep = canStep ?? throw new ArgumentNullException(nameof(canStep));
            _step = step ?? throw new ArgumentNullException(nameof(step));
        }

        public int StepsPerSecond => _steps.StepsPerSecond;

        public int MaxStepsPerFrame => _steps.MaxStepsPerFrame;

        public double StepSeconds => _steps.StepSeconds;

        // 進めた刻みの数を返す。刻みが進まなかったフレームの押下は、次に進む刻みまで持ち越す。
        // canStep が false になった後の刻みは持ち越さずに捨てる。持ち越すと、遊び直した最初のフレームに終わった後の刻みがまとめて進むため。
        public int Advance(TInput input, int presses, double frameSeconds)
        {
            _presses.Add(presses);
            var steps = _steps.Advance(frameSeconds);
            var ran = 0;
            for (; ran < steps && _canStep(); ran++)
            {
                _step(_withPresses(input, _presses.TakePresses()));
            }

            return ran;
        }

        public void Reset()
        {
            _steps.Reset();
            _presses.Clear();
        }
    }
}

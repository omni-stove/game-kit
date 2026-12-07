using System;
using GameKit.Core;

namespace TopDown.Core
{
    // 描画の 1 フレームを Spec の固定の刻みに分けて Game を進める。可変の秒で進めると、回避の距離や制限時間がフレームレートで変わるため。
    // Unity に依存させないのは、フレームレートを変えても結果が同じことを機器無しで確かめるため。
    public sealed class FrameClock
    {
        private readonly FixedStep _steps;
        private readonly ButtonLatch _presses = new ButtonLatch();

        public FrameClock(Spec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _steps = new FixedStep(spec.StepsPerSecond, spec.MaxStepsPerFrame);
            StepSeconds = spec.StepSeconds;
        }

        public float StepSeconds { get; }

        // 進めた刻みの数を返す。刻みが進まなかったフレームの回避と攻撃の押下は、次に進む刻みまで持ち越す。
        public int Advance(Game game, InputFrame input, double frameSeconds)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            _presses.Add(input.Presses);
            var steps = _steps.Advance(frameSeconds);
            var ran = 0;
            for (; ran < steps && game.State == GameModeState.Playing; ran++)
            {
                game.Step(input.WithPresses(_presses.TakePresses()), StepSeconds);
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

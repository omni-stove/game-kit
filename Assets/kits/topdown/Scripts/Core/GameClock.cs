using System;
using GameKit.Core;

namespace TopDown.Core
{
    // Bootstrap とテストで同じ刻みの数え方と押下の持ち越しを使うよう、Game を進める FrameClock の作り方を 1 か所に置く。
    public static class GameClock
    {
        public static FrameClock<InputFrame> For(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var spec = game.Content.Spec;
            var stepSeconds = spec.StepSeconds;
            return new FrameClock<InputFrame>(
                spec.StepsPerSecond,
                spec.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => game.State == GameModeState.Playing,
                input => game.Step(input, stepSeconds));
        }
    }
}

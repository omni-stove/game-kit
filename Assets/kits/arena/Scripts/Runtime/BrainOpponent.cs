using System;
using Arena.Core;

namespace Arena.Runtime
{
    // 相手の機体を Brain で動かす。試合ごとに Brain を作り直すのは、Brain が 1 つの試合の機体を握って考えるため。
    public sealed class BrainOpponent : IOpponentDriver
    {
        private Game _game;
        private int _robotId;

        public BrainOpponent(int seed = 0)
        {
            Seed = seed;
        }

        // 同じ種なら同じ試合で同じ動きになる。
        public int Seed { get; }

        public Brain Brain { get; private set; }

        public InputFrame Drive(Game game, int robotId, float deltaSeconds)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (Brain == null || !ReferenceEquals(game, _game) || robotId != _robotId)
            {
                Brain = new Brain(game, robotId, Seed);
                _game = game;
                _robotId = robotId;
            }

            return Brain.Think(deltaSeconds);
        }
    }
}

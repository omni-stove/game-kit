using System;
using System.Collections.Generic;
using GameKit.Samples.Arena.Core;

namespace GameKit.Samples.Arena.Runtime
{
    // 手元の機体のほか (相手と味方) を、core の LockOnBrain の木を回す Brain で動かす。試合ごとに Brain を作り直すのは、Brain が 1 つの試合の機体を握って考えるため。
    public sealed class BrainOpponent : IOpponentDriver
    {
        private readonly Dictionary<int, Brain> _brains = new Dictionary<int, Brain>();
        private Game _game;

        public BrainOpponent(int seed = 0)
        {
            Seed = seed;
        }

        // 同じ種なら同じ試合で同じ動きになる。機体ごとの種は Seed に機体の id を足して分け、同じ木の味方と相手が同じ揺らぎで動かないようにする。
        public int Seed { get; }

        // 最後に Drive で動かした機体の Brain。
        public Brain Brain { get; private set; }

        public Brain BrainOf(int robotId)
        {
            return _brains.TryGetValue(robotId, out var brain) ? brain : null;
        }

        public InputFrame Drive(Game game, int robotId, float deltaSeconds)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (!ReferenceEquals(game, _game))
            {
                _brains.Clear();
                _game = game;
            }

            if (!_brains.TryGetValue(robotId, out var brain))
            {
                brain = new Brain(game, robotId, unchecked(Seed + robotId));
                _brains.Add(robotId, brain);
            }

            Brain = brain;
            return brain.Think(deltaSeconds);
        }
    }
}

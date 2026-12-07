using System;

namespace Rpg.Core
{
    // 戦闘ごとの種は最初に渡した種から引き、同じ種で始めたゲームなら何度戦っても同じ流れになるようにする。
    public sealed class BattleMode : GameKit.Core.IMode<ModeKind, Game>
    {
        private readonly Random _seeds;

        public BattleMode(BattleSpec spec, int seed)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _seeds = new Random(seed);
        }

        public event Action<Battle> Started;

        public event Action<Battle> Finished;

        public ModeKind Kind => ModeKind.Battle;

        public BattleSpec Spec { get; }

        public Battle Current { get; private set; }

        public void Enter(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            // 群れを決めずに戦闘へ入ったときは戦う相手がいないので、戦闘を作らずにゲームへ任せる。
            if (game.Encounter == null)
            {
                Current = null;
                return;
            }

            Current = new Battle(game, game.Encounter, Spec, _seeds.Next());
            Started?.Invoke(Current);
        }

        public void Leave(Game game)
        {
            var battle = Current;
            Current = null;
            if (battle != null)
            {
                Finished?.Invoke(battle);
            }
        }

        public void Tick(Game game, float deltaSeconds)
        {
        }
    }
}

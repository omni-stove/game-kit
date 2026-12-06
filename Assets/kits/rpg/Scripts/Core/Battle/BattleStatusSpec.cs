using GameKit.Core;

namespace Rpg.Core
{
    // core の StatusEffects は秒で数えるので、1 ターンを 1 秒として渡す。
    public sealed class BattleStatusSpec
    {
        public const int DefaultTurns = 3;
        public const BattleStatusPhase DefaultPhase = BattleStatusPhase.TurnEnd;
        public const int DefaultDamagePerTurn = 0;
        public const bool DefaultSkipsTurn = false;

        internal const float SecondsPerTurn = 1f;

        public BattleStatusSpec(
            string id,
            int turns = DefaultTurns,
            BattleStatusPhase phase = DefaultPhase,
            int damagePerTurn = DefaultDamagePerTurn,
            bool skipsTurn = DefaultSkipsTurn,
            string nameKey = null,
            string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Turns = SpecGuard.AtLeast(turns, 1, nameof(turns));
            Phase = SpecGuard.Defined(phase, nameof(phase));
            DamagePerTurn = SpecGuard.NonNegative(damagePerTurn, nameof(damagePerTurn));
            SkipsTurn = skipsTurn;
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Effect = new StatusEffectSpec(Id, Turns * SecondsPerTurn, SecondsPerTurn, DamagePerTurn, VisualId);
        }

        public string Id { get; }

        public int Turns { get; }

        public BattleStatusPhase Phase { get; }

        public int DamagePerTurn { get; }

        public bool SkipsTurn { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public StatusEffectSpec Effect { get; }
    }
}

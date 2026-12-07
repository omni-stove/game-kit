using GameKit.Core;

namespace Rpg.Core
{
    // core の StatusEffects は秒で数えるので、1 ターンを 1 秒として渡す。
    // staysAfterBattle の状態異常は戦闘の後も仲間に残り、メニューの道具や宿で治すか、次の戦闘で残りのターンを数え切るまで続く。
    public sealed class BattleStatusSpec
    {
        public const int DefaultTurns = 3;
        public const BattleStatusPhase DefaultPhase = BattleStatusPhase.TurnEnd;
        public const int DefaultDamagePerTurn = 0;
        public const bool DefaultSkipsTurn = false;
        public const bool DefaultStaysAfterBattle = false;

        internal const float SecondsPerTurn = 1f;

        public BattleStatusSpec(
            string id,
            int turns = DefaultTurns,
            BattleStatusPhase phase = DefaultPhase,
            int damagePerTurn = DefaultDamagePerTurn,
            bool skipsTurn = DefaultSkipsTurn,
            string nameKey = null,
            string visualId = null,
            bool staysAfterBattle = DefaultStaysAfterBattle)
        {
            Id = SpecLists.Id(id, nameof(id));
            Turns = SpecGuard.AtLeast(turns, 1, nameof(turns));
            Phase = SpecGuard.Defined(phase, nameof(phase));
            DamagePerTurn = SpecGuard.NonNegative(damagePerTurn, nameof(damagePerTurn));
            SkipsTurn = skipsTurn;
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            StaysAfterBattle = staysAfterBattle;
            Effect = EffectFor(Turns);
        }

        public string Id { get; }

        public int Turns { get; }

        public BattleStatusPhase Phase { get; }

        public int DamagePerTurn { get; }

        public bool SkipsTurn { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public bool StaysAfterBattle { get; }

        public StatusEffectSpec Effect { get; }

        // 戦闘の外へ持ち出した残りのターンで付け直すときに使う。
        public StatusEffectSpec EffectFor(int turns)
        {
            return new StatusEffectSpec(Id, SpecGuard.AtLeast(turns, 1, nameof(turns)) * SecondsPerTurn, SecondsPerTurn, DamagePerTurn, VisualId);
        }

        // 秒の端数は数え残したターンとして切り上げ、持ち出しで 1 ターン分を失わないようにする。
        public static int TurnsOf(float remainingSeconds)
        {
            return System.Math.Max(1, (int)System.Math.Ceiling(remainingSeconds / SecondsPerTurn - 1e-4f));
        }
    }
}

namespace Rpg.Core
{
    // 文は持たず Id と数だけを持ち、どう見せるかは UI がこの列を読んで決める。
    public sealed class BattleEvent
    {
        public BattleEvent(BattleEventKind kind, int round, string actorId = null, string targetId = null, string id = null, int amount = 0, bool critical = false)
        {
            Kind = kind;
            Round = round;
            ActorId = actorId ?? string.Empty;
            TargetId = targetId ?? string.Empty;
            Id = id ?? string.Empty;
            Amount = amount;
            Critical = critical;
        }

        public BattleEventKind Kind { get; }

        public int Round { get; }

        public string ActorId { get; }

        public string TargetId { get; }

        public string Id { get; }

        public int Amount { get; }

        public bool Critical { get; }

        public override string ToString()
        {
            return Kind + " r" + Round + " " + ActorId + " -> " + TargetId + " [" + Id + "] " + Amount + (Critical ? " critical" : string.Empty);
        }
    }
}

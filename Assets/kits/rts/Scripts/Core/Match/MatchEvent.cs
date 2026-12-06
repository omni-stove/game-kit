namespace Rts.Core
{
    public enum MatchEventKind
    {
        UnitSpawned,
        UnitDestroyed,
        BuildingPlaced,
        BuildingDestroyed,
        SiteDepleted,
        OrderRefused,
        OrderDone,
        OrderFailed,
        FactionDefeated,
        Ended,
    }

    // 1 刻みの間に起きたこと。画面や音はこれと状態から作る。
    // entityId はユニット・建物・置き場の Id (陣営や試合のイベントでは 0)、typeId は種類の Id (命令のイベントでは命令の種類の Id)。
    // Ended の factionId は勝った陣営で、引き分けなら null。
    public readonly struct MatchEvent
    {
        public MatchEvent(MatchEventKind kind, int tick, int entityId, string factionId, string typeId)
        {
            Kind = kind;
            Tick = tick;
            EntityId = entityId;
            FactionId = factionId;
            TypeId = typeId;
        }

        public MatchEventKind Kind { get; }

        public int Tick { get; }

        public int EntityId { get; }

        public string FactionId { get; }

        public string TypeId { get; }
    }
}

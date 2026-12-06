namespace Rts.Core
{
    public enum EconomyEventKind
    {
        // entityId は運んだ作業員、sourceId は受け取った建物、typeId は資源、amount は量。
        Delivered,

        // entityId は建てた建物、typeId は建物の種類。置いたことは Game の BuildingPlaced が知らせる。
        Constructed,

        // entityId は作ったユニット、sourceId は作った建物、typeId はユニットの種類。
        Produced,

        // 列の先頭が人口の上限で進めなくなった刻みに 1 度。entityId は建物、typeId はユニットの種類。
        ProductionBlocked,
    }

    // 1 刻みの間に経済で起きたこと。Game の MatchEvent と同じく、画面や音はこれと状態から作る。
    public readonly struct EconomyEvent
    {
        public EconomyEvent(EconomyEventKind kind, int tick, int entityId, int sourceId, string factionId, string typeId, int amount)
        {
            Kind = kind;
            Tick = tick;
            EntityId = entityId;
            SourceId = sourceId;
            FactionId = factionId;
            TypeId = typeId;
            Amount = amount;
        }

        public EconomyEventKind Kind { get; }

        public int Tick { get; }

        public int EntityId { get; }

        public int SourceId { get; }

        public string FactionId { get; }

        public string TypeId { get; }

        public int Amount { get; }
    }
}

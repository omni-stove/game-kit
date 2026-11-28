namespace GameKit.Core
{
    public readonly struct StatusEffectTick
    {
        public StatusEffectTick(string kindId, int damage, int? sourceId, string sourceItemId)
        {
            KindId = kindId ?? string.Empty;
            Damage = damage;
            SourceId = sourceId;
            SourceItemId = sourceItemId ?? string.Empty;
        }

        public string KindId { get; }

        public int Damage { get; }

        public int? SourceId { get; }

        public string SourceItemId { get; }
    }
}

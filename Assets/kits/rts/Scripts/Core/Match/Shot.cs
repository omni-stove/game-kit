namespace Rts.Core
{
    // 1 発の弾。画面や音はこれから作る。damage は装甲の倍率を掛けた後の値。
    public readonly struct Shot
    {
        public Shot(int tick, int attackerId, int targetId, int damage)
        {
            Tick = tick;
            AttackerId = attackerId;
            TargetId = targetId;
            Damage = damage;
        }

        public int Tick { get; }

        public int AttackerId { get; }

        public int TargetId { get; }

        public int Damage { get; }
    }
}

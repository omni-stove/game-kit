namespace Rts.Core
{
    // 狙える相手の 1 つ。狙いの選び方が比べる値だけを持つ。
    public readonly struct TargetCandidate
    {
        public TargetCandidate(int entityId, float gap, int health, int lastHitTick)
        {
            EntityId = entityId;
            Gap = gap;
            Health = health;
            LastHitTick = lastHitTick;
        }

        public int EntityId { get; }

        // 撃つ側の体の縁から相手の体の縁までのマスの数。
        public float Gap { get; }

        public int Health { get; }

        // この相手が撃つ側を最後に撃った刻み。撃ってきていなければ 0。
        public int LastHitTick { get; }
    }
}

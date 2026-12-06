namespace RailShooter.Core
{
    public sealed class BossPart
    {
        internal BossPart(Boss boss, BossPartKind kind, Target target)
        {
            Boss = boss;
            Kind = kind;
            Target = target;
            GunTimer = kind.Gun?.Interval ?? 0f;
        }

        public Boss Boss { get; }

        public BossPartKind Kind { get; }

        public Target Target { get; }

        public bool IsDestroyed => !Target.IsAlive;

        // 次に撃つまでの秒数。
        internal float GunTimer { get; set; }
    }
}

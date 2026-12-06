using System;

namespace Arena.Core
{
    // 組んだ機体の能力。RobotStatsComposer が作る。
    public sealed class RobotStats
    {
        public RobotStats(BodyStats body, ShotPatternSpec gun, ShotPatternSpec bomb, ShotPatternSpec pod)
        {
            Body = body ?? throw new ArgumentNullException(nameof(body));
            Gun = gun ?? throw new ArgumentNullException(nameof(gun));
            Bomb = bomb ?? throw new ArgumentNullException(nameof(bomb));
            Pod = pod ?? throw new ArgumentNullException(nameof(pod));
        }

        public BodyStats Body { get; }

        public ShotPatternSpec Gun { get; }

        public ShotPatternSpec Bomb { get; }

        public ShotPatternSpec Pod { get; }

        public int MaxHealth => Body.MaxHealth;

        public float Weight => Body.Weight;

        public float DownResistance => Body.DownResistance;

        public float WalkSpeed => Body.WalkSpeed;

        public int JumpCount => Body.JumpCount;

        public float JumpPower => Body.JumpPower;

        public float AirDashSpeed => Body.AirDashSpeed;

        public int AirDashCount => Body.AirDashCount;

        public float LandingLagSeconds => Body.LandingLagSeconds;

        public ShotPatternSpec ShotOf(PartSlot slot)
        {
            switch (slot)
            {
                case PartSlot.Gun:
                    return Gun;
                case PartSlot.Bomb:
                    return Bomb;
                case PartSlot.Pod:
                    return Pod;
                default:
                    throw new ArgumentOutOfRangeException(nameof(slot), slot, "only gun, bomb and pod shoot");
            }
        }
    }
}

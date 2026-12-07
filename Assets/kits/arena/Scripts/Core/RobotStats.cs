using System;
using GameKit.Core;
using GameKit.World;

namespace Arena.Core
{
    // 組んだ機体の能力。RobotStatsComposer が作る。
    public sealed class RobotStats
    {
        // 能力の id を parts.json と tuning.json の項目名にそろえるのは、後でパーツを StatSheet の補正にしたときに同じ名前で指せるようにするため。
        public const string MaxHealthStat = JsonParts.MaxHealthItem;
        public const string WeightStat = JsonParts.WeightItem;
        public const string DownResistanceStat = JsonParts.DownResistanceItem;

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

        // 動きの能力は mover が読む id で入れる。id を mover に合わせないと、AerialMover が作るときに無い能力として断る。
        public StatSheet ToSheet(AerialMoverSpec mover)
        {
            if (mover == null)
            {
                throw new ArgumentNullException(nameof(mover));
            }

            return new StatSheet(new StatSheetSpec(stats: new[]
            {
                new StatSpec(MaxHealthStat, MaxHealth),
                new StatSpec(WeightStat, Weight),
                new StatSpec(DownResistanceStat, DownResistance),
                new StatSpec(mover.WalkSpeedStat, WalkSpeed),
                new StatSpec(mover.JumpCountStat, JumpCount),
                new StatSpec(mover.JumpPowerStat, JumpPower),
                new StatSpec(mover.AirDashSpeedStat, AirDashSpeed),
                new StatSpec(mover.AirDashCountStat, AirDashCount),
                new StatSpec(mover.LandingLagSecondsStat, LandingLagSeconds),
            }));
        }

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

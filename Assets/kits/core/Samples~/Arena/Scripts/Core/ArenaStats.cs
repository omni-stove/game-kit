using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 機体のステータスの id と、tuning.json の baseStats を書かなかったときの基の値。
    // 動きの id を AerialMoverSpec の既定にそろえるのは、AerialMover が機体の StatSheet をそのまま読めるようにするため。
    public static class ArenaStats
    {
        public const string MaxHealth = "maxHealth";
        public const string Weight = "weight";
        public const string DownResistance = "downResistance";
        public const string WalkSpeed = AerialMoverSpec.DefaultWalkSpeedStat;
        public const string JumpCount = AerialMoverSpec.DefaultJumpCountStat;
        public const string JumpPower = AerialMoverSpec.DefaultJumpPowerStat;
        public const string AirDashSpeed = AerialMoverSpec.DefaultAirDashSpeedStat;
        public const string AirDashCount = AerialMoverSpec.DefaultAirDashCountStat;
        public const string LandingLagSeconds = AerialMoverSpec.DefaultLandingLagSecondsStat;

        public const float DefaultMaxHealth = 600f;
        public const float DefaultWeight = 1f;
        public const float DefaultDownResistance = 1f;
        public const float DefaultWalkSpeed = 8f;
        public const float DefaultJumpCount = 2f;
        public const float DefaultJumpPower = 10f;
        public const float DefaultAirDashSpeed = 16f;
        public const float DefaultAirDashCount = 1f;
        public const float DefaultLandingLagSeconds = 0.3f;

        // 体力は 1 を下回ると試合の始めから倒れている。
        public const float MinMaxHealth = 1f;

        // 受けたダウン値をこの値で割るので、補正で 0 以下に届かない下限を置く。
        public const float DefaultMinDownResistance = 0.1f;

        // 定数配列を直接渡すと CA1861 になるので、欄に置く。
        private static readonly string[] _required =
        {
            MaxHealth, DownResistance, WalkSpeed, JumpCount, JumpPower, AirDashSpeed, AirDashCount, LandingLagSeconds,
        };

        // 機体が読むので baseStats に欠かせないステータス。重さは読まないので、書かなくてもよい。
        public static IReadOnlyList<string> Required { get; } = Array.AsReadOnly(_required);

        public static StatSheetSpec DefaultBaseStats { get; } = new StatSheetSpec(stats: new[]
        {
            new StatSpec(MaxHealth, DefaultMaxHealth, MinMaxHealth),
            new StatSpec(Weight, DefaultWeight, 0f),
            new StatSpec(DownResistance, DefaultDownResistance, DefaultMinDownResistance),
            new StatSpec(WalkSpeed, DefaultWalkSpeed, 0f),
            new StatSpec(JumpCount, DefaultJumpCount, 0f),
            new StatSpec(JumpPower, DefaultJumpPower, 0f),
            new StatSpec(AirDashSpeed, DefaultAirDashSpeed, 0f),
            new StatSpec(AirDashCount, DefaultAirDashCount, 0f),
            new StatSpec(LandingLagSeconds, DefaultLandingLagSeconds, 0f),
        });

        // 機体が読むステータスが無い・補正で読めない値に届きうる表なら、その理由を返す。読めるなら null。
        public static string ProblemOf(StatSheetSpec stats)
        {
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            foreach (var id in Required)
            {
                if (stats.Find(id) == null)
                {
                    return "the base stats need the stat '" + id + "'";
                }
            }

            if (!(stats.Find(MaxHealth).Min >= MinMaxHealth))
            {
                return "the stat '" + MaxHealth + "' needs a min of at least " + MinMaxHealth + ", so that no parts start a robot defeated";
            }

            if (!(stats.Find(DownResistance).Min > 0f))
            {
                return "the stat '" + DownResistance + "' needs a min above 0, because down power is divided by it";
            }

            return null;
        }

        // StatSheet の値は float なので、丸めてから体力の整数にする。
        public static int HealthOf(float value)
        {
            if (float.IsNaN(value) || value < MinMaxHealth)
            {
                return (int)MinMaxHealth;
            }

            return value >= int.MaxValue ? int.MaxValue : (int)Math.Round(value);
        }
    }
}

using System;
using System.Collections.Generic;

namespace Shooter.Core
{
    // シューターだけが数える統計の Id。Core の PlayerStat に置かないのは、頭への命中や近接はジャンルに依る数だから。
    // 実績・課題・リーダーボードの JSON の stat に書く。Id はプロフィールに保存するので変えない。
    public static class ShooterStats
    {
        public const string Headshots = "headshots";
        public const string MeleeKills = "melee-kills";

        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[] { Headshots, MeleeKills });

        public static bool IsKnown(string stat)
        {
            foreach (var name in Names)
            {
                if (Is(stat, name))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Is(string stat, string expected)
        {
            return string.Equals(stat, expected, StringComparison.Ordinal);
        }
    }
}

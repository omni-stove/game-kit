using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Net
{
    // 通信対戦は人 2 人の 1 対 1 なので、部屋を立てた側を Alpha の 1 機目、入った側を Bravo の 2 機目に置く。
    public static class NetSeats
    {
        public const int HostRobotId = 0;
        public const int GuestRobotId = 1;

        public const Team HostTeam = Team.Alpha;
        public const Team GuestTeam = Team.Bravo;

        public static IReadOnlyList<Entrant> Entrants(string hostRobotId, RobotBuild hostBuild, string guestRobotId, RobotBuild guestBuild)
        {
            return new[] { new Entrant(hostRobotId, HostTeam, hostBuild), new Entrant(guestRobotId, GuestTeam, guestBuild) };
        }
    }
}

using System;
using GameKit.Core;

namespace Arena.Core
{
    // 試合に出る 1 機。robotId は見た目・名前・思考の木を引く robots.json の id。
    public sealed class Entrant
    {
        // stats は robots.json の組でなく持ち主が組んだパーツで出すときの能力。null なら robots.json の組の能力。
        public Entrant(string robotId, Team team, RobotStats stats = null)
        {
            RobotId = robotId ?? throw new ArgumentNullException(nameof(robotId));
            if (!Enum.IsDefined(typeof(Team), team))
            {
                throw new ArgumentOutOfRangeException(nameof(team), team, "team is not a valid Team");
            }

            Team = team;
            Stats = stats;
        }

        public string RobotId { get; }

        public Team Team { get; }

        public Side Side => Side.FromTeam(Team);

        public RobotStats Stats { get; }
    }
}

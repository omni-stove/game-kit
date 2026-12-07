using System;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 試合に出る 1 機。robotId は見た目・名前・思考の木を引く robots.json の id。
    public sealed class Entrant
    {
        // build は robots.json の組でなく持ち主が組んだパーツで出すときの組。null なら robots.json の組。
        public Entrant(string robotId, Team team, RobotBuild build = null)
        {
            RobotId = robotId ?? throw new ArgumentNullException(nameof(robotId));
            if (!Enum.IsDefined(typeof(Team), team))
            {
                throw new ArgumentOutOfRangeException(nameof(team), team, "team is not a valid Team");
            }

            Team = team;
            Build = build;
        }

        public string RobotId { get; }

        public Team Team { get; }

        public Side Side => Side.FromTeam(Team);

        public RobotBuild Build { get; }
    }
}

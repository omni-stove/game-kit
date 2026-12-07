using System;

namespace GameKit.Core
{
    public sealed class LeaderStandingWin : IWinCondition
    {
        private readonly ISideLeaders _leaders;

        public LeaderStandingWin(ISideLeaders leaders)
        {
            _leaders = leaders ?? throw new ArgumentNullException(nameof(leaders));
        }

        public double? ScoreLimit => null;

        public ModeOutcome CheckStanding(ModeSession session) => ModeOutcome.Undecided;

        public ModeOutcome CheckTimeUp(ModeSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            var sides = _leaders.LeaderSides;
            var standingCount = 0;
            Side standing = default;
            foreach (var side in sides)
            {
                if (!_leaders.HasLeaderFallen(side))
                {
                    standingCount++;
                    standing = side;
                }
            }

            // リーダーが 1 陣営にしかいない (相手が空だった) ときに勝ちと決めないよう、両陣営にリーダーがいたときだけ比べる。
            return standingCount == 1 && sides.Count > 1 ? ModeOutcome.Win(standing) : ModeOutcome.Undecided;
        }
    }
}

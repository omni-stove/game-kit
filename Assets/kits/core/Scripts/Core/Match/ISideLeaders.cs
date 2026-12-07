using System.Collections.Generic;

namespace GameKit.Core
{
    public interface ISideLeaders
    {
        IReadOnlyList<Side> LeaderSides { get; }

        bool HasLeaderFallen(Side side);
    }
}

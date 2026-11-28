using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // core に 1 人で遊ぶ陣営の分け方が無いので、シューターの SingleTeam と同じものをここで持つ (README の「core に足りないもの」)。
    public sealed class TopDownSoloLayout : ITeamLayout
    {
        private readonly Side[] _sides;

        public TopDownSoloLayout(Side side)
        {
            _sides = new[] { side };
        }

        public Side Side => _sides[0];

        public IReadOnlyList<Side> FixedSides => _sides;

        public int? Capacity => 1;

        public bool Contains(Side side) => side == _sides[0];

        public Side? Assign(int joinIndex, Func<Side, int> memberCount)
        {
            if (memberCount == null)
            {
                throw new ArgumentNullException(nameof(memberCount));
            }

            return memberCount(_sides[0]) < 1 ? _sides[0] : (Side?)null;
        }
    }
}

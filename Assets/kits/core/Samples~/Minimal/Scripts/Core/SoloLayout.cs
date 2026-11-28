using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // core にはジャンルの陣営の分け方が無いので、1 人で遊ぶ分だけをサンプルで持つ。
    public sealed class SoloLayout : ITeamLayout
    {
        private readonly Side[] _sides;

        public SoloLayout(Side side)
        {
            Side = side;
            _sides = new[] { side };
        }

        public Side Side { get; }

        public IReadOnlyList<Side> FixedSides => _sides;

        public int? Capacity => 1;

        public bool Contains(Side side) => side == Side;

        public Side? Assign(int joinIndex, Func<Side, int> memberCount)
        {
            if (memberCount == null)
            {
                throw new ArgumentNullException(nameof(memberCount));
            }

            return memberCount(Side) < 1 ? Side : (Side?)null;
        }
    }
}

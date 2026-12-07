using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 入った順ではなく空いている陣営で決めるのは、抜けた人の後に入った人が空いた側へ入れるようにするため。
    public sealed class DuelLayout : ITeamLayout
    {
        private readonly Side[] _sides;

        public DuelLayout(Side first, Side second)
        {
            if (first == second)
            {
                throw new ArgumentException("the two sides must differ", nameof(second));
            }

            _sides = new[] { first, second };
        }

        public static DuelLayout Default { get; } = new DuelLayout(Side.Alpha, Side.Bravo);

        public Side First => _sides[0];

        public Side Second => _sides[1];

        public IReadOnlyList<Side> FixedSides => _sides;

        public int? Capacity => 1;

        public bool Contains(Side side) => side == _sides[0] || side == _sides[1];

        public Side? Assign(int joinIndex, Func<Side, int> memberCount)
        {
            if (memberCount == null)
            {
                throw new ArgumentNullException(nameof(memberCount));
            }

            foreach (var side in _sides)
            {
                if (memberCount(side) < 1)
                {
                    return side;
                }
            }

            return null;
        }
    }
}

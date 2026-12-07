using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class SoloLayout : ITeamLayout
    {
        public const int DefaultCapacity = 1;

        private readonly Side[] _sides;

        // 定員を null で無しにできるのは、皆で 1 つの陣営を守る遊び方 (シューターの Horde) も同じ型で受けるため。
        public SoloLayout(Side side, int? capacity = DefaultCapacity)
        {
            if (capacity.HasValue && capacity.Value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 1, or null for no limit");
            }

            _sides = new[] { side };
            Capacity = capacity;
        }

        public Side Side => _sides[0];

        public IReadOnlyList<Side> FixedSides => _sides;

        public int? Capacity { get; }

        public bool Contains(Side side) => side == _sides[0];

        public Side? Assign(int joinIndex, Func<Side, int> memberCount)
        {
            if (joinIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(joinIndex), joinIndex, "joinIndex must not be negative");
            }

            if (memberCount == null)
            {
                throw new ArgumentNullException(nameof(memberCount));
            }

            if (!Capacity.HasValue)
            {
                return _sides[0];
            }

            return memberCount(_sides[0]) < Capacity.Value ? _sides[0] : (Side?)null;
        }
    }
}

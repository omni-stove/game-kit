using System;

namespace GameKit.Core
{
    public static class MenuFocus
    {
        public const int None = -1;

        public static int Move(int current, int step, int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "count must not be negative");
            }

            if (count == 0)
            {
                return None;
            }

            if (current < 0 || current >= count)
            {
                return step < 0 ? count - 1 : 0;
            }

            var next = (current + step) % count;
            return next < 0 ? next + count : next;
        }
    }
}

using System;
using System.Globalization;

namespace GameKit.Runtime
{
    public static class GroupHoldLog
    {
        public const string Tag = "[GroupHold]";

        public static string Describe(GroupHold hold)
        {
            if (hold == null)
            {
                throw new ArgumentNullException(nameof(hold));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "holding={0}/{1} elapsed={2:0.00}/{3:0.00}",
                hold.HoldingCount,
                hold.Spec.RequiredCount,
                hold.ElapsedSeconds,
                hold.Spec.HoldSeconds);
        }
    }
}

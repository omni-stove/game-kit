using System.Globalization;

namespace GameKit.Core
{
    public static class TimeOfDayLog
    {
        public const string LogTag = "[TimeOfDay]";

        public static string TuningRejected(string reason)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} {1}; using the default values instead", LogTag, reason);
        }
    }
}

using GameKit.Core;

namespace GameKit.Runtime
{
    public static class TelemetryHostLog
    {
        public const string LogTag = TelemetryLog.Tag;

        public static string NoFactory(string host)
        {
            return $"{LogTag} '{host}' was not installed through TelemetryHost.Install; nothing is recorded";
        }
    }
}

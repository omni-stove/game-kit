using System.Globalization;

namespace GameKit.Runtime
{
    public static class StickDeadzoneLog
    {
        // shooter から移す前と同じタグで出し、ログを読む側の絞り込みを変えないため。
        public const string LogTag = AppliedInputBindings.LogTag;

        public static string Applied(string assetName, float deadzone, int bindings)
        {
            return $"{LogTag} stick deadzone {deadzone.ToString("0.###", CultureInfo.InvariantCulture)} on {bindings} bindings of '{assetName}'";
        }

        public static string Removed(string assetName, int bindings)
        {
            return $"{LogTag} removed the stick deadzone from {bindings} bindings of '{assetName}'";
        }

        public static string NoActions()
        {
            return $"{LogTag} project-wide Input Actions are not set; the stick deadzone setting is not applied";
        }
    }
}

using GameKit.Core;

namespace GameKit.Runtime
{
    public static class VolumeSettingsLog
    {
        public const string Tag = "[Audio]";

        public static string Problem(string key, string problem)
        {
            return Tag + " volume settings '" + key + "': " + problem + "; using the default or the nearest valid value";
        }

        public static string HandlerThrew(string message)
        {
            return Tag + " a volume change handler threw: " + message;
        }

        public static string ParameterNotExposed(string mixer, string parameter, VolumeChannel channel)
        {
            return Tag + " the audio mixer '" + mixer + "' has no exposed parameter '" + parameter + "' for the "
                + channel + " volume; that volume is not applied";
        }
    }
}

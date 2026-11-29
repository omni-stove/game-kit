namespace GameKit.Runtime
{
    public static class TouchControlsLog
    {
        public const string LogTag = "[Touch]";

        public static string Unreadable(string sourceName, string reason)
        {
            return $"{LogTag} touch controls '{sourceName}' could not be read ({reason}); using the built-in layout";
        }

        public static string UnknownId(string kind, string id, string sourceName)
        {
            return $"{LogTag} touch controls '{sourceName}' has no {kind} with the id '{id}'; this touch control stays off";
        }

        public static string NoActions(string id, string action)
        {
            return $"{LogTag} '{id}' is tied to the action '{action}' but no Input Actions asset is wired or set as the project-wide actions; this touch control stays off";
        }

        public static string UnknownAction(string id, string action, string assetName)
        {
            return $"{LogTag} '{id}' is tied to the action '{action}', which Input Actions '{assetName}' does not have; this touch control stays off";
        }

        public static string NoBinding(string id, string action, string layout)
        {
            return $"{LogTag} '{id}' found no gamepad {layout} binding on the action '{action}'; bind one or set controlPath. This touch control stays off";
        }

        public static string NoControl(string id, string controlPath)
        {
            return $"{LogTag} '{id}' could not drive the control '{controlPath}'; this touch control stays off";
        }

        public static string BindingDeadzoneSkipped(string controlPath, float min, float max)
        {
            return $"{LogTag} binding deadzone min={min} max={max} on '{controlPath}' is not 0 <= min < max <= 1; skipped";
        }

        public static string Ready(string id, string controlPath)
        {
            return $"{LogTag} '{id}' drives '{controlPath}'";
        }
    }
}

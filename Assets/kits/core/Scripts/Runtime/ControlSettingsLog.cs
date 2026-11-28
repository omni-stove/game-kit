namespace GameKit.Runtime
{
    public static class ControlSettingsLog
    {
        public const string Tag = "[Settings]";

        // 保存を読む警告はシューターのキットにあった頃から [Input] で出していて、ログを拾う側を変えないよう残す。
        public const string StoreTag = "[Input]";

        public static string Problem(string key, string problem)
        {
            return $"{StoreTag} control settings '{key}': {problem}; using the default or the nearest valid value";
        }

        public static string HandlerThrew(string message)
        {
            return $"{Tag} a settings change handler threw: {message}";
        }

        public static string ApplyHookThrew(string message)
        {
            return $"{Tag} the game's settings hook threw: {message}";
        }
    }
}

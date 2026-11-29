namespace GameKit.Core
{
    public static class ButtonGlyphLog
    {
        public const string LogTag = "[Input]";

        public static string Unreadable(string sourceName, string reason)
        {
            return $"{LogTag} button glyphs '{sourceName}' could not be read ({reason}); no button glyphs are shown";
        }
    }
}

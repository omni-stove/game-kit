namespace GameKit.Core
{
    public static class TextKeys
    {
        // Inspector で欄を空にしても、引くキーが無くならないよう既定値へ戻す。
        public static string Or(string key, string fallback)
        {
            return string.IsNullOrEmpty(key) ? fallback : key;
        }
    }
}

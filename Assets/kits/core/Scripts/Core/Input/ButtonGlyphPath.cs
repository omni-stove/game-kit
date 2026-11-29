namespace GameKit.Core
{
    public sealed class ButtonGlyphPath
    {
        public ButtonGlyphPath(string path, string key)
        {
            Path = SpecLists.Id(path, nameof(path));
            Key = SpecLists.Id(key, nameof(key));
        }

        public string Path { get; }

        public string Key { get; }
    }
}

namespace GameKit.Core
{
    // 読んだ JSON の中身と、誤りを知らせるときに示す出どころ (アセットのパスなど)。中身が null なら見つからなかった。
    public readonly struct ContentSource
    {
        public ContentSource(string text, string name)
        {
            Text = text;
            Name = name ?? string.Empty;
        }

        public string Text { get; }

        public string Name { get; }

        public bool Found => Text != null;
    }
}

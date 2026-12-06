namespace Rpg.Core
{
    public readonly struct Source
    {
        public Source(string text, string name)
        {
            Text = text;
            Name = name ?? string.Empty;
        }

        public string Text { get; }

        public string Name { get; }

        public bool Found => Text != null;
    }
}

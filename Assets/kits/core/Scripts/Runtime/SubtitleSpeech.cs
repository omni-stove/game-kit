namespace GameKit.Runtime
{
    public readonly struct SubtitleSpeech
    {
        public SubtitleSpeech(string speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }

        public string Speaker { get; }

        public string Text { get; }
    }
}

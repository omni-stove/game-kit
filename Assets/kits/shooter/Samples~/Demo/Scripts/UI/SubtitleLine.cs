namespace Shooter.Runtime
{
    public readonly struct SubtitleLine
    {
        public SubtitleLine(string kindId, string text, float expiresAt)
            : this(kindId, null, text, expiresAt)
        {
        }

        private SubtitleLine(string kindId, string speaker, string text, float expiresAt)
        {
            KindId = kindId;
            Speaker = speaker;
            Text = text;
            ExpiresAt = expiresAt;
        }

        public static SubtitleLine Speech(string speaker, string text, float expiresAt)
        {
            return new SubtitleLine(null, speaker ?? string.Empty, text, expiresAt);
        }

        // 話した内容の行では null。
        public string KindId { get; }

        public string Speaker { get; }

        public bool IsSpeech => Speaker != null;

        public string Text { get; }

        public float ExpiresAt { get; }
    }
}

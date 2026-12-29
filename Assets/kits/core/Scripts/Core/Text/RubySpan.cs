namespace GameKit.Core
{
    // RubyText.Body の Start から Length 文字 (char) の上に Reading を添える。
    public readonly struct RubySpan
    {
        public RubySpan(int start, int length, string reading)
        {
            Start = SpecGuard.NonNegative(start, nameof(start));
            Length = SpecGuard.AtLeast(length, 1, nameof(length));
            Reading = SpecLists.Id(reading, nameof(reading));
        }

        public int Start { get; }

        public int Length { get; }

        public int End => Start + Length;

        public string Reading { get; }
    }
}

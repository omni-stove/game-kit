namespace GameKit.Core
{
    public sealed class VoicePatternPart
    {
        public VoicePatternPart(VoicePatternPartKind kind, string value)
        {
            Kind = SpecGuard.Defined(kind, nameof(kind));
            Value = value ?? string.Empty;
        }

        public VoicePatternPartKind Kind { get; }

        // Text なら VoiceText.Normalize でそろえた文字列、Word と Slot なら Id。
        public string Value { get; }
    }
}

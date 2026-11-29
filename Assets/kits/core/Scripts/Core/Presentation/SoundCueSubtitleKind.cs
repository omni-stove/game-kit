namespace GameKit.Core
{
    public sealed class SoundCueSubtitleKind
    {
        public SoundCueSubtitleKind(string id, string textKey)
        {
            Id = SpecLists.Id(id, nameof(id));
            TextKey = SpecLists.Id(textKey, nameof(textKey));
        }

        // SoundCue.KindId と同じ Id。
        public string Id { get; }

        public string TextKey { get; }
    }
}

namespace GameKit.Core
{
    public sealed class BacklogEntry
    {
        public BacklogEntry(string lineKey, string speakerKey = null)
        {
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            SpeakerKey = SpecGuard.NameKey(speakerKey);
        }

        // 言語を切り替えた後に開いても今の言語で読めるよう、文でなくキーで持つ。
        public string LineKey { get; }

        // 空なら地の文
        public string SpeakerKey { get; }
    }
}

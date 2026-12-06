namespace GameKit.Core
{
    public sealed class StoryLine
    {
        public StoryLine(string lineKey, string speakerKey = null, string expressionId = null)
        {
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            SpeakerKey = SpecGuard.NameKey(speakerKey);
            ExpressionId = SpecGuard.ReferenceId(expressionId);
        }

        // 文言は言語ごとにゲームが引くので、キーだけを持つ。
        public string LineKey { get; }

        // 空なら地の文
        public string SpeakerKey { get; }

        // 空なら表情を変えない。
        public string ExpressionId { get; }
    }
}

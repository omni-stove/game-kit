namespace GameKit.Core
{
    public sealed class StoryLine
    {
        public StoryLine(string lineKey, string speakerKey = null, string expressionId = null, string speakerId = null)
        {
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            SpeakerKey = SpecGuard.NameKey(speakerKey);
            ExpressionId = SpecGuard.ReferenceId(expressionId);
            SpeakerId = SpecGuard.ReferenceId(speakerId);
        }

        // 文言は言語ごとにゲームが引くので、キーだけを持つ。
        public string LineKey { get; }

        // 空なら地の文
        public string SpeakerKey { get; }

        // 空なら表情を変えない。
        public string ExpressionId { get; }

        // 話者の名前のキーと別に持つのは、名前の文言を替えても、ゲームが立ち絵や声を出す人物を Id で引けるようにするため。空なら人物を指さない。
        public string SpeakerId { get; }
    }
}

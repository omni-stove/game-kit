namespace GameKit.Core
{
    // 文そのものではなくテキスト表のキーを持たせ、言語の切り替えを表示の側に任せる。
    public sealed class CutsceneSubtitle
    {
        public CutsceneSubtitle(string textKey, float atSeconds)
        {
            TextKey = SpecLists.Id(textKey, nameof(textKey));
            AtSeconds = SpecGuard.NonNegativeFinite(atSeconds, nameof(atSeconds));
        }

        public string TextKey { get; }

        // カットの頭から数えた秒数。
        public float AtSeconds { get; }
    }
}

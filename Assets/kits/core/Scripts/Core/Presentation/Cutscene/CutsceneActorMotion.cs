namespace GameKit.Core
{
    // トリガーでなくステートで持たせるのは、飛ばした先でも「今どのステートに居るか」が時刻だけで一つに決まるようにするため。
    public sealed class CutsceneActorMotion
    {
        public const float DefaultFadeSeconds = 0.2f;

        public const int DefaultLayer = 0;

        public CutsceneActorMotion(string actorId, string state, float atSeconds, float fadeSeconds = DefaultFadeSeconds, int layer = DefaultLayer)
        {
            ActorId = SpecLists.Id(actorId, nameof(actorId));
            State = SpecLists.Id(state, nameof(state));
            AtSeconds = SpecGuard.NonNegativeFinite(atSeconds, nameof(atSeconds));
            FadeSeconds = SpecGuard.NonNegativeFinite(fadeSeconds, nameof(fadeSeconds));
            Layer = SpecGuard.NonNegative(layer, nameof(layer));
        }

        public string ActorId { get; }

        // Animator のステート名。
        public string State { get; }

        // カットの頭から数えた、ステートへ移り始める秒数。
        public float AtSeconds { get; }

        // 前のステートから移る秒数。0 なら切り替える。
        public float FadeSeconds { get; }

        public int Layer { get; }
    }
}

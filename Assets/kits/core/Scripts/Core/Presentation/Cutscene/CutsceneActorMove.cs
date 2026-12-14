namespace GameKit.Core
{
    // 動かす先を座標でなく目印の Id で持たせ、置き場所をシーンの側で決められるようにする。
    public sealed class CutsceneActorMove
    {
        public CutsceneActorMove(string actorId, string toAnchorId, float atSeconds, float seconds)
        {
            ActorId = SpecLists.Id(actorId, nameof(actorId));
            ToAnchorId = SpecLists.Id(toAnchorId, nameof(toAnchorId));
            AtSeconds = SpecGuard.NonNegativeFinite(atSeconds, nameof(atSeconds));
            Seconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
        }

        public string ActorId { get; }

        // 役者はこの目印の位置と向きへ移る。
        public string ToAnchorId { get; }

        // カットの頭から数えた、動き始める秒数。
        public float AtSeconds { get; }

        // 0 なら AtSeconds でその場に置く。
        public float Seconds { get; }

        public float EndSeconds => AtSeconds + Seconds;
    }
}

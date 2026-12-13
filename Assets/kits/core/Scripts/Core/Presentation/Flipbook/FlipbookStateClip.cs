namespace GameKit.Core
{
    public sealed class FlipbookStateClip
    {
        public FlipbookStateClip(string stateKey, string clipId)
        {
            StateKey = SpecLists.Id(stateKey, nameof(stateKey));
            ClipId = SpecLists.Id(clipId, nameof(clipId));
        }

        public string StateKey { get; }

        public string ClipId { get; }
    }
}

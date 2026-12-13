namespace GameKit.Core
{
    // コマの絵は持たない。絵はエンジン側でクリップの Id ごとに差し替えるので、ここは進め方だけを持つ。
    public sealed class FlipbookSpec
    {
        public const float DefaultFramesPerSecond = 12f;

        public const FlipbookWrap DefaultWrap = FlipbookWrap.Repeat;

        public FlipbookSpec(string id, float framesPerSecond = DefaultFramesPerSecond, FlipbookWrap wrap = DefaultWrap)
        {
            Id = SpecLists.Id(id, nameof(id));
            FramesPerSecond = SpecGuard.PositiveFinite(framesPerSecond, nameof(framesPerSecond));
            Wrap = SpecGuard.Defined(wrap, nameof(wrap));
        }

        public string Id { get; }

        public float FramesPerSecond { get; }

        public FlipbookWrap Wrap { get; }
    }
}

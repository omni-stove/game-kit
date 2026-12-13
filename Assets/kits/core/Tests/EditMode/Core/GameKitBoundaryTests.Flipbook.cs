namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea FlipbookArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(FlipbookSpec),
                typeof(FlipbookWrap),
                typeof(FlipbookJson),
                typeof(FlipbookClock),
                typeof(FlipbookStateClip),
                typeof(FlipbookStateMap),
                typeof(FlipbookStateMapJson),
            },
            new[]
            {
                typeof(FlipbookSpec),
                typeof(FlipbookWrap),
                typeof(FlipbookJson),
                typeof(FlipbookClock),
                typeof(FlipbookStateClip),
                typeof(FlipbookStateMap),
                typeof(FlipbookStateMapJson),
            });
    }
}

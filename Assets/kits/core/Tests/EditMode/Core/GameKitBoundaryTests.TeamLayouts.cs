namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TeamLayoutsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(SoloLayout),
                typeof(DuelLayout),
            },
            new[]
            {
                typeof(SoloLayout),
                typeof(DuelLayout),
            });
    }
}

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ContentSourceArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ContentSource),
                typeof(ContentSourceProblem),
                typeof(ContentSourceReader),
                typeof(ContentLog),
                typeof(KitLog),
            },
            new[]
            {
                typeof(ContentSource),
                typeof(ContentSourceProblem),
                typeof(ContentSourceReader),
                typeof(ContentLog),
                typeof(KitLog),
            });
    }
}

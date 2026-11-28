namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ReplayArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ReplayFile),
                typeof(ReplayReader),
                typeof(ReplayWriter),
                typeof(ReplaySpec),
                typeof(ReplayJson),
            },
            new[]
            {
                typeof(ReplayFile),
                typeof(ReplayReader),
                typeof(ReplayWriter),
            });
    }
}

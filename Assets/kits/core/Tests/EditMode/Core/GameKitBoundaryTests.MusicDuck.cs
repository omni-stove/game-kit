namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea MusicDuckArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(MusicDuckSpec),
                typeof(MusicDuckJson),
                typeof(MusicDuckModel),
            },
            new[]
            {
                typeof(MusicDuckSpec),
                typeof(MusicDuckJson),
                typeof(MusicDuckModel),
            });
    }
}

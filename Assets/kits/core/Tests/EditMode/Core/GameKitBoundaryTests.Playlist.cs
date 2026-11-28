namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea PlaylistArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(Playlist),
                typeof(PlaylistCursor),
                typeof(PlaylistJson),
                typeof(PlaylistLog),
            },
            new[]
            {
                typeof(PlaylistCursor),
                typeof(PlaylistLog),
            });
    }
}

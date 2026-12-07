namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea OverheadArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(OverheadCameraSpec),
                typeof(OverheadCameraJson),
                typeof(GridMinimapSpec),
                typeof(GridMinimapJson),
                typeof(GridMinimapLayout),
            },
            new[]
            {
                typeof(OverheadCameraSpec),
                typeof(OverheadCameraJson),
                typeof(GridMinimapSpec),
                typeof(GridMinimapJson),
                typeof(GridMinimapLayout),
            });
    }
}

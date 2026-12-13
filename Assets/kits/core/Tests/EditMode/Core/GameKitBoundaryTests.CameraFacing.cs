namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CameraFacingArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CameraFacing),
                typeof(CameraFacingRotation),
            },
            new[]
            {
                typeof(CameraFacing),
                typeof(CameraFacingRotation),
            });
    }
}

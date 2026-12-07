namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CameraFramingArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CameraFramingSpec),
                typeof(CameraFramingJson),
                typeof(CameraFramingModel),
            },
            new[]
            {
                typeof(CameraFramingSpec),
                typeof(CameraFramingJson),
                typeof(CameraFramingModel),
            });
    }
}

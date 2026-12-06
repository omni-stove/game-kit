namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CameraFeelArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CameraFeelSpec),
                typeof(CameraFeelJson),
                typeof(CameraFeelModel),
                typeof(CameraFeelInput),
                typeof(CameraFeelSample),
            },
            new[]
            {
                typeof(CameraFeelSpec),
                typeof(CameraFeelJson),
                typeof(CameraFeelModel),
                typeof(CameraFeelInput),
                typeof(CameraFeelSample),
            });
    }
}

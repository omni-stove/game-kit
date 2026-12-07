namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CameraFollowArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CameraFollowSpec),
                typeof(CameraFollowJson),
                typeof(CameraFollowModel),
                typeof(CameraFollowSample),
                typeof(CameraBounds),
            },
            new[]
            {
                typeof(CameraFollowSpec),
                typeof(CameraFollowJson),
                typeof(CameraFollowModel),
                typeof(CameraFollowSample),
                typeof(CameraBounds),
            });
    }
}

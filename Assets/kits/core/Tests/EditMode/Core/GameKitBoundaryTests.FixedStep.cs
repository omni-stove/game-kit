namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea FixedStepArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(FixedStep),
                typeof(FrameClock<>),
            },
            new[]
            {
                typeof(FixedStep),
                typeof(FrameClock<>),
            });
    }
}

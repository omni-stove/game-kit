namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SaveArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ISaveStorage),
            },
            new[]
            {
                typeof(ISaveStorage),
            });
    }
}

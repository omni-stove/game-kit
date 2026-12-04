namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea WorldStateArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(WorldStateLedger),
                typeof(WorldStateEntry),
            },
            new[]
            {
                typeof(WorldStateLedger),
                typeof(WorldStateEntry),
            });
    }
}

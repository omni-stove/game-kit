namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CombatArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(DownedTracker),
                typeof(ReviveStep),
                typeof(ReviveRejection),
                typeof(ReviveHoldTable),
                typeof(ReviveHold),
            },
            new[]
            {
                typeof(DownedTracker),
                typeof(ReviveHoldTable),
                typeof(ReviveHold),
            });
    }
}

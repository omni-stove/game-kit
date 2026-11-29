namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea AutoPauseArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(AutoPause),
                typeof(AutoPauseCause),
                typeof(AutoPauseSpec),
                typeof(AutoPauseJson),
            },
            new[]
            {
                typeof(AutoPause),
                typeof(AutoPauseSpec),
                typeof(AutoPauseJson),
            });
    }
}

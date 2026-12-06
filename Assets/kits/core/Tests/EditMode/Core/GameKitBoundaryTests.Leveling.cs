namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea LevelingArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(LevelGrowthSpec),
                typeof(LevelCurveSpec),
                typeof(LevelCurveJson),
                typeof(LevelProgress),
                typeof(LevelGrowth),
            },
            new[]
            {
                typeof(LevelCurveSpec),
                typeof(LevelCurveJson),
                typeof(LevelProgress),
                typeof(LevelGrowth),
            });
    }
}

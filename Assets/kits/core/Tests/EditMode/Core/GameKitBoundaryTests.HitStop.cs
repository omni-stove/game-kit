namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea HitStopArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(HitStop),
                typeof(HitStopSpec),
                typeof(HitStopStrength),
                typeof(HitStopJson),
                typeof(HitStopOutcome),
                typeof(HitStopResult),
            },
            new[]
            {
                typeof(HitStop),
                typeof(HitStopSpec),
                typeof(HitStopStrength),
                typeof(HitStopJson),
                typeof(HitStopResult),
            });
    }
}

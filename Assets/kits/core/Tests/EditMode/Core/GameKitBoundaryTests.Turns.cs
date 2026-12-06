namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TurnsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(TurnOrderTieBreak),
                typeof(TurnOrderSpec),
                typeof(TurnOrderJson),
                typeof(TurnOrder),
            },
            new[]
            {
                typeof(TurnOrderSpec),
                typeof(TurnOrderJson),
                typeof(TurnOrder),
            });
    }
}

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea FactionsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(FactionRelation),
                typeof(FactionSpec),
                typeof(FactionRelationRule),
                typeof(FactionTable),
                typeof(FactionJson),
            },
            new[]
            {
                typeof(FactionSpec),
                typeof(FactionRelationRule),
                typeof(FactionTable),
                typeof(FactionJson),
            });
    }
}

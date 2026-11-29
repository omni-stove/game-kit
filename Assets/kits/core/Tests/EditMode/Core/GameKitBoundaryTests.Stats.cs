namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea StatsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(StatModifierKind),
                typeof(StatModifier),
                typeof(ActiveStatModifier),
                typeof(StatSpec),
                typeof(StatSheetSpec),
                typeof(StatSheet),
                typeof(StatSheetJson),
            },
            new[]
            {
                typeof(StatModifier),
                typeof(StatSpec),
                typeof(StatSheetSpec),
                typeof(StatSheet),
                typeof(StatSheetJson),
            });
    }
}

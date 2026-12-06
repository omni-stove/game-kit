namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea GearArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(GearSlotSpec),
                typeof(GearItemSpec),
                typeof(GearSpec),
                typeof(GearJson),
                typeof(GearResult),
                typeof(GearSlots),
            },
            new[]
            {
                typeof(GearSpec),
                typeof(GearJson),
                typeof(GearSlots),
            });
    }
}

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea AbilitiesArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(AbilityPhase),
                typeof(AbilitySlot),
                typeof(AbilitySlotStep),
                typeof(AbilitySpec),
                typeof(AbilityUseBlock),
                typeof(AbilitySelection),
            },
            new[]
            {
                typeof(AbilitySlot),
                typeof(AbilitySpec),
                typeof(AbilitySelection),
            });
    }
}

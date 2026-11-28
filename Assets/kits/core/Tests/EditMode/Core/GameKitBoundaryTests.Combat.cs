namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CombatArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(StatusEffects),
                typeof(ActiveStatusEffect),
                typeof(StatusEffectTick),
                typeof(StatusEffectSpec),
            },
            new[]
            {
                typeof(StatusEffects),
                typeof(ActiveStatusEffect),
                typeof(StatusEffectTick),
                typeof(StatusEffectSpec),
            });
    }
}

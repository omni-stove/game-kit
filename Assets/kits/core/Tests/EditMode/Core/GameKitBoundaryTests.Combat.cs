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
                typeof(StatusEffects),
                typeof(ActiveStatusEffect),
                typeof(StatusEffectTick),
                typeof(StatusEffectSpec),
                typeof(StaggerKind),
                typeof(StaggerOutcome),
                typeof(StaggerVerdict),
                typeof(KnockbackForce),
            },
            new[]
            {
                typeof(DownedTracker),
                typeof(ReviveHoldTable),
                typeof(ReviveHold),
                typeof(StatusEffects),
                typeof(ActiveStatusEffect),
                typeof(StatusEffectTick),
                typeof(StatusEffectSpec),
                typeof(StaggerVerdict),
                typeof(KnockbackForce),
            });
    }
}

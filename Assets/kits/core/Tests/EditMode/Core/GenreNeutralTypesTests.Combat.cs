using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] CombatTypes =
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
            typeof(DamageLedger),
            typeof(AssistSpec),
            typeof(AssistJson),
        };
    }
}

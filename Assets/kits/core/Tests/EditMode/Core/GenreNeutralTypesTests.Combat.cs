using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] CombatTypes =
        {
            typeof(StatusEffects),
            typeof(ActiveStatusEffect),
            typeof(StatusEffectTick),
            typeof(StatusEffectSpec),
        };
    }
}

using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] StatsTypes =
        {
            typeof(StatModifierKind),
            typeof(StatModifier),
            typeof(ActiveStatModifier),
            typeof(StatSpec),
            typeof(StatSheetSpec),
            typeof(StatSheet),
            typeof(StatSheetJson),
        };
    }
}

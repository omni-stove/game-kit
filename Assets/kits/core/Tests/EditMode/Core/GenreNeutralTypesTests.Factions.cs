using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] FactionTypes =
        {
            typeof(FactionRelation),
            typeof(FactionSpec),
            typeof(FactionRelationRule),
            typeof(FactionTable),
            typeof(FactionJson),
        };
    }
}

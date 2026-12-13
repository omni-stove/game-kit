using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] DestructionTypes =
        {
            typeof(StructureLayout),
            typeof(StructureIntegrity),
            typeof(StructureDamageResult),
            typeof(DebrisCrushDamage),
        };
    }
}

using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] DestructionTypes =
        {
            typeof(DestructibleStructure),
            typeof(DestructiblePiece),
            typeof(DebrisPool),
            typeof(DebrisSpawnKind),
            typeof(StructureDamage),
            typeof(IStructureHittable),
            typeof(VisualPrefab),
        };
    }
}

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea DestructionArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(StructureLayout),
                typeof(StructureIntegrity),
                typeof(StructureDamageResult),
                typeof(DebrisCrushDamage),
            },
            new[]
            {
                typeof(StructureLayout),
                typeof(StructureIntegrity),
                typeof(StructureDamageResult),
                typeof(DebrisCrushDamage),
            });
    }
}

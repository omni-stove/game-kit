using GameKit.World;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea WorldArea = new KitArea(
            "GameKit.World",
            new[]
            {
                typeof(IWorldCollision),
                typeof(BvhWorldCollision),
                typeof(WorldGeometry),
                typeof(CapsuleMover),
                typeof(MinHeap),
            },
            new[]
            {
                typeof(WorldGeometry),
                typeof(MinHeap),
            });
    }
}

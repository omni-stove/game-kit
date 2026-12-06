namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CrowdArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CrowdSpec),
                typeof(CrowdJson),
                typeof(CrowdGrid),
                typeof(FlowField),
                typeof(FlowFieldCache),
                typeof(CrowdVisibility),
                typeof(VisionGrid),
                typeof(ProximityHit),
                typeof(ProximityGrid),
                typeof(CrowdSeparation),
            },
            new[]
            {
                typeof(CrowdSpec),
                typeof(CrowdJson),
                typeof(CrowdGrid),
                typeof(FlowField),
                typeof(FlowFieldCache),
                typeof(VisionGrid),
                typeof(ProximityGrid),
                typeof(CrowdSeparation),
            });
    }
}

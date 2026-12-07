using GameKit.World;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea MotionArea = new KitArea(
            "GameKit.World",
            new[]
            {
                typeof(Jump),
                typeof(LadderEntry),
                typeof(LadderOutcome),
                typeof(LadderSpec),
                typeof(LadderLog),
                typeof(MovingPlatformSpec),
                typeof(PlatformRoute),
                typeof(PlatformRouteKind),
                typeof(PlatformRide),
                typeof(PlatformMotion),
            },
            new[]
            {
                typeof(Jump),
                typeof(LadderEntry),
                typeof(LadderOutcome),
                typeof(LadderSpec),
                typeof(LadderLog),
                typeof(MovingPlatformSpec),
                typeof(PlatformRoute),
                typeof(PlatformRouteKind),
                typeof(PlatformRide),
                typeof(PlatformMotion),
            });
    }
}

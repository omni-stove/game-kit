using GameKit.World;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea MotionArea = new KitArea(
            "GameKit.World",
            new[]
            {
                typeof(AerialMover),
                typeof(AerialMoverJson),
                typeof(AerialMoverSpec),
                typeof(AirJump),
                typeof(Jump),
                typeof(JumpBuffer),
                typeof(JumpArc),
                typeof(JumpArcJson),
                typeof(JumpGrace),
                typeof(LadderEntry),
                typeof(LadderOutcome),
                typeof(LadderSpec),
                typeof(LadderLog),
                typeof(MovingPlatformSpec),
                typeof(PlatformRoute),
                typeof(PlatformRouteKind),
                typeof(PlatformRide),
                typeof(PlatformMotion),
                typeof(VerticalStep),
                typeof(WallKick),
            },
            new[]
            {
                typeof(AerialMover),
                typeof(AerialMoverJson),
                typeof(AerialMoverSpec),
                typeof(AirJump),
                typeof(Jump),
                typeof(JumpBuffer),
                typeof(JumpArc),
                typeof(JumpArcJson),
                typeof(JumpGrace),
                typeof(LadderEntry),
                typeof(LadderOutcome),
                typeof(LadderSpec),
                typeof(LadderLog),
                typeof(MovingPlatformSpec),
                typeof(PlatformRoute),
                typeof(PlatformRouteKind),
                typeof(PlatformRide),
                typeof(PlatformMotion),
                typeof(VerticalStep),
                typeof(WallKick),
            });
    }
}

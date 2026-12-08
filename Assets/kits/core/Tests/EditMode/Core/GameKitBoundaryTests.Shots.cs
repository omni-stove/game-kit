namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ShotsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ShotKind),
                typeof(ShotKinds),
                typeof(ShotPatternSpec),
                typeof(ShotPatternJson),
                typeof(ShotPatternPart),
                typeof(Projectile),
                typeof(ShotEmitter),
                typeof(ShotHit),
                typeof(ShotReach),
                typeof(ShotArc),
            },
            new[]
            {
                typeof(ShotKinds),
                typeof(ShotPatternSpec),
                typeof(ShotPatternJson),
                typeof(ShotPatternPart),
                typeof(Projectile),
                typeof(ShotEmitter),
                typeof(ShotHit),
                typeof(ShotReach),
                typeof(ShotArc),
            });
    }
}

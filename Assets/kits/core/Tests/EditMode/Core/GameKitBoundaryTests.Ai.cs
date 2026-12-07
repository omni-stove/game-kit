namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea AiArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(EnemyPerception),
                typeof(IPerceptionContributor),
                typeof(HostileSelector),
                typeof(HostileCandidate),
                typeof(EnemyState),
                typeof(AwarenessStage),
                typeof(LockOnBrain),
                typeof(ILockOnView),
                typeof(LockOnSelf),
                typeof(LockOnFoe),
                typeof(LockOnWeapon),
                typeof(LockOnIntent),
            },
            new[]
            {
                typeof(EnemyPerception),
                typeof(IPerceptionContributor),
                typeof(HostileSelector),
                typeof(HostileCandidate),
                typeof(LockOnBrain),
                typeof(ILockOnView),
                typeof(LockOnSelf),
                typeof(LockOnFoe),
                typeof(LockOnWeapon),
                typeof(LockOnIntent),
            });
    }
}

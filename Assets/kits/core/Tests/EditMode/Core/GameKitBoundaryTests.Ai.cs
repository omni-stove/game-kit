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
            },
            new[]
            {
                typeof(EnemyPerception),
                typeof(IPerceptionContributor),
                typeof(HostileSelector),
                typeof(HostileCandidate),
            });
    }
}

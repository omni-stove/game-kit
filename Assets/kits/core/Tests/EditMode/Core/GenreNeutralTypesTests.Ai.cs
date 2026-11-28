using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] AiTypes =
        {
            typeof(AwarenessStage),
            typeof(EnemyPerception),
            typeof(EnemyState),
            typeof(HostileCandidate),
            typeof(HostileSelector),
            typeof(IPerceptionContributor),
        };
    }
}

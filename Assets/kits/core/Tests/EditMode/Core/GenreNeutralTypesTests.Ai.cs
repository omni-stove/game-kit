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
            typeof(AwarenessMeter),
            typeof(AwarenessPosture),
            typeof(AwarenessSighting),
            typeof(AwarenessSpec),
            typeof(StuckMonitor),
            typeof(StuckRecovery),
            typeof(CoverHeight),
            typeof(CoverPoint),
            typeof(CoverPointSelector),
            typeof(SoundStimulus),
            typeof(SoundCueKinds),
        };
    }
}

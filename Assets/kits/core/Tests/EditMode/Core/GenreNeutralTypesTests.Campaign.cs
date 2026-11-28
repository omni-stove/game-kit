using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] CampaignTypes =
        {
            typeof(Mission),
            typeof(MissionState),
            typeof(MissionReporter),
            typeof(Objective),
            typeof(ObjectiveState),
            typeof(ObjectiveProgress),
            typeof(ObjectiveZone),
            typeof(ObjectiveZoneMode),
            typeof(BossPhases),
            typeof(BossPhases<>),
            typeof(BossPhaseChange<>),
            typeof(BossPhaseTrigger),
            typeof(BossPhaseContext),
            typeof(CampaignDifficulty),
            typeof(CampaignLaunch),
            typeof(CampaignLaunchOptions),
            typeof(CampaignNotice),
            typeof(CampaignSave),
            typeof(CampaignSave<>),
            typeof(CampaignSaveLookup),
            typeof(CampaignSaveSlots),
            typeof(TutorialObservation),
            typeof(TutorialStatus),
        };
    }
}

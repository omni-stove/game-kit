using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        private static readonly string[] _tutorialObservationProperties = { "Actions", "DeltaSeconds", "Hits", "MovedMeters" };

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

        // 照準・リロード・しゃがみ・遮蔽はジャンルが決める行動なので、観測は行動の Id の集まりとして持ち、名前の付いた値にしない。
        [Test]
        public void TheTutorialObservationNamesNoGenreAction()
        {
            var properties = typeof(TutorialObservation)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            var flags = typeof(TutorialObservation)
                .GetConstructors()
                .SelectMany(constructor => constructor.GetParameters())
                .Where(parameter => parameter.ParameterType == typeof(bool))
                .Select(parameter => parameter.Name)
                .ToArray();

            Assert.That(properties, Is.EqualTo(_tutorialObservationProperties));
            Assert.That(flags, Is.Empty);
        }
    }
}

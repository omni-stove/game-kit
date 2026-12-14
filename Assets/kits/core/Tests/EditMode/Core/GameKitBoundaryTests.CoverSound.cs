using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CoverSoundArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CoverHeight),
                typeof(CoverPoint),
                typeof(CoverPointSelector),
                typeof(SoundStimulus),
                typeof(SoundCueKinds),
            },
            new[]
            {
                typeof(CoverPoint),
                typeof(CoverPointSelector),
                typeof(SoundStimulus),
                typeof(SoundCueKinds),
            });

        [TestCaseSource(nameof(CoverSoundTypes))]
        public void CoverAndSoundTypesUseNoGenreType(Type type)
        {
            var foreign = MemberTypesOf(type)
                .Where(used => !IsSystemOrKitType(used))
                .Select(used => used.FullName)
                .Distinct()
                .ToArray();

            Assert.That(foreign, Is.Empty, type.Name);
        }

        [Test]
        public void TheCoverCheckSeesThePrivatePointsAndTheirHeight()
        {
            var selector = MemberTypesOf(typeof(CoverPointSelector)).ToArray();
            var point = MemberTypesOf(typeof(CoverPoint)).ToArray();

            Assert.That(selector, Has.Member(typeof(CoverPoint)), "the private point array");
            Assert.That(selector, Has.Member(typeof(IReadOnlyList<>)));
            Assert.That(point, Has.Member(typeof(CoverHeight)));
        }

        [Test]
        public void CoverPointSelectorKeepsTheShooterKitDefaults()
        {
            Assert.That(CoverPointSelector.DefaultMaxDistance, Is.EqualTo(15f));
            Assert.That(CoverPointSelector.DefaultMaxCoverAngleDegrees, Is.EqualTo(60f));
            Assert.That(CoverPointSelector.DefaultMinThreatDistance, Is.EqualTo(2f));
        }

        private static readonly string[] _expectedCueNames = { "gunshot", "footstep", "explosion", "reload", "clatter" };

        [Test]
        public void SoundCueKindsKeepTheIdsTheShooterSubtitleFileUses()
        {
            Assert.That(SoundCueKinds.Names, Is.EqualTo(_expectedCueNames));
        }

        private static IEnumerable<TestCaseData> CoverSoundTypes()
        {
            return CoverSoundArea.Types.Select(type => new TestCaseData(type));
        }
    }
}

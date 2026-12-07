using System;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class LandmarkSpecTests
    {
        private static readonly string[] _aliases = { "浅瀬" };

        [Test]
        public void ALandmarkWithoutAReadingHasNoVoice()
        {
            var landmark = new LandmarkSpec("ford", new Cell(4, 3), nameKey: "landmark.ford");

            Assert.That(landmark.Voice, Is.Null);
            Assert.That(landmark.Reading, Is.Empty);
            Assert.That(landmark.Aliases, Is.Empty);
            Assert.That(landmark.NameKey, Is.EqualTo("landmark.ford"));
        }

        [Test]
        public void ALandmarkWithAReadingCanBeCalled()
        {
            var landmark = new LandmarkSpec("ford", new Cell(4, 3), "あさせ", _aliases);

            Assert.That(landmark.Voice.Id, Is.EqualTo("ford"));
            Assert.That(landmark.Reading, Is.EqualTo("あさせ"));
            Assert.That(landmark.Aliases, Is.EqualTo(_aliases));
        }

        [Test]
        public void AliasesWithoutAReadingAreRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => new LandmarkSpec("ford", new Cell(4, 3), null, _aliases));

            Assert.That(e.ParamName, Is.EqualTo("aliases"));
        }

        [Test]
        public void MapsTakeLandmarksWithoutReadings()
        {
            var map = new MapSpec(
                "plain",
                rows: Battlefield.Rows(8, 8),
                sites: Array.Empty<SiteSpec>(),
                starts: new[]
                {
                    new StartSpec(FactionSpec.BlueId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(0, 0)) }, null),
                    new StartSpec(FactionSpec.RedId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, new Cell(5, 5)) }, null),
                },
                landmarks: new[] { new LandmarkSpec("a", new Cell(2, 2)), new LandmarkSpec("b", new Cell(3, 3)) });

            Assert.That(map.Landmarks, Has.Count.EqualTo(2));
            Assert.That(map.TryFindLandmark("b", out var found), Is.True);
            Assert.That(found.Voice, Is.Null);
        }
    }
}

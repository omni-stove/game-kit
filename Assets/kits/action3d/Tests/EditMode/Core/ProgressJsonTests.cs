using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class ProgressJsonTests
    {
        private const string _slot = "action3d";

        private static readonly string[] _written = { "meadow.star.far", "cavern.star.near" };
        private static readonly string[] _readBack = { "cavern.star.near", "meadow.star.far" };

        private static readonly string[] _towerStar = { "tower.star.top" };
        private static readonly string[] _leftOutLines =
        {
            "action3d save JSON 'action3d' item 'stars[0]' names the star 'gone.star', which is not in the stages",
            "action3d save JSON 'action3d' item 'bestCoins[0].stage' names the stage 'gone', which is not in the stages",
        };

        private static WorldSpec World => WorldSpec.Default;

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var progress = new Progress(
                _written,
                new Dictionary<string, int> { { WorldSpec.MeadowId, 3 }, { WorldSpec.CavernId, 0 } });

            var read = ProgressJson.Read(ProgressJson.Write(progress), _slot, World);

            Assert.That(read.Stars, Is.EqualTo(_readBack));
            Assert.That(read.BestCoins[WorldSpec.MeadowId], Is.EqualTo(3));
            Assert.That(read.BestCoins[WorldSpec.CavernId], Is.EqualTo(0));
            Assert.That(read.BestCoins, Does.Not.ContainKey(WorldSpec.TowerId));
            Assert.That(read.StageIds, Is.EqualTo(new[] { WorldSpec.CavernId, WorldSpec.MeadowId }));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            var saved = ProgressJson.Write(new Progress(
                _written,
                new Dictionary<string, int> { { WorldSpec.MeadowId, 3 }, { WorldSpec.CavernId, 0 } }));
            Assert.That(saved, Does.Contain("\"version\": 1"));

            Assert.That(ProgressJson.Write(ProgressJson.Read(saved, _slot, World)), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheMessage()
        {
            var e = Assert.Throws<FormatException>(() => ProgressJson.Read("{ \"version\": 2, \"stars\": [], \"bestCoins\": [] }", _slot, World));

            Assert.That(e.Message, Is.EqualTo("action3d save JSON 'action3d' item 'version' is invalid: version 2 is newer than the current version 1"));
        }

        [Test]
        public void AnEmptyProgressReadsBackEmpty()
        {
            var empty = new Progress(Array.Empty<string>(), new Dictionary<string, int>());

            var read = ProgressJson.Read(ProgressJson.Write(empty), _slot, World);

            Assert.That(read.Stars, Is.Empty);
            Assert.That(read.BestCoins, Is.Empty);
        }

        [Test]
        public void StarsAndStagesThatAreGoneAreLeftOutAndTheRestIsRead()
        {
            const string json = "{ \"version\": 1, \"stars\": [\"gone.star\", \"tower.star.top\"], "
                + "\"bestCoins\": [{ \"stage\": \"gone\", \"coins\": 4 }, { \"stage\": \"tower\", \"coins\": 2 }] }";
            var leftOut = new List<string>();

            var read = ProgressJson.Read(json, _slot, World, leftOut.Add);

            Assert.That(read.Stars, Is.EqualTo(_towerStar));
            Assert.That(read.BestCoins, Is.EqualTo(new Dictionary<string, int> { { WorldSpec.TowerId, 2 } }));
            Assert.That(leftOut, Is.EqualTo(_leftOutLines));
        }

        [Test]
        public void ARefusedSaveTellsNothingAboutWhatWasLeftOut()
        {
            const string json = "{ \"version\": 1, \"stars\": [\"gone.star\"], \"bestCoins\": [{ \"stage\": \"tower\", \"coins\": -1 }] }";
            var leftOut = new List<string>();

            Assert.Throws<FormatException>(() => ProgressJson.Read(json, _slot, World, leftOut.Add));
            Assert.That(leftOut, Is.Empty);
        }

        [Test]
        public void StarsThatAreGoneAreLeftOutEvenWithNoOneToTell()
        {
            var read = ProgressJson.Read("{ \"version\": 1, \"stars\": [\"gone.star\"] }", _slot, World);

            Assert.That(read.Stars, Is.Empty);
        }

        [TestCase("{ \"version\": 2, \"stars\": [], \"bestCoins\": [] }", "version")]
        [TestCase("{ \"stars\": [], \"bestCoins\": [] }", "version")]
        [TestCase("{ \"version\": 1, \"bestCoins\": [] }", "stars")]
        [TestCase("{ \"version\": 1, \"stars\": [\"tower.star.top\", \"tower.star.top\"] }", "stars[1]")]
        [TestCase("{ \"version\": 1, \"stars\": [\"gone.star\", \"gone.star\"] }", "stars[1]")]
        [TestCase("{ \"version\": 1, \"stars\": [], \"bestCoins\": [{ \"stage\": \"gone\", \"coins\": -1 }] }", "bestCoins[0].coins")]
        [TestCase("{ \"version\": 1, \"stars\": [], \"bestCoins\": [{ \"stage\": \"hub\", \"coins\": -1 }] }", "bestCoins[0].coins")]
        [TestCase("{ \"version\": 1, \"stars\": [], \"bestCoins\": [{ \"stage\": \"hub\", \"coins\": 1 }, { \"stage\": \"hub\", \"coins\": 2 }] }", "bestCoins[1].stage")]
        [TestCase("{ \"version\": 1, \"stars\": [], \"lives\": 3 }", "lives")]
        public void ASaveThatDoesNotFitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<FormatException>(() => ProgressJson.Read(json, _slot, World));

            Assert.That(e.Message, Does.Contain("'" + item + "'"));
        }

        [Test]
        public void TextThatIsNotJsonIsRefused()
        {
            Assert.Throws<FormatException>(() => ProgressJson.Read("{ \"version\": ", _slot, World));
        }
    }
}

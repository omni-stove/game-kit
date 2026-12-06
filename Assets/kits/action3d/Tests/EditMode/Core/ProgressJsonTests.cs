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

        private static WorldSpec World => WorldSpec.Default;

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var progress = new Progress(
                _written,
                new Dictionary<string, int> { { WorldSpec.MeadowId, 3 }, { WorldSpec.CavernId, 0 } });

            var read = ProgressJson.Read(ProgressJson.Write(progress), _slot, World);

            Assert.That(read.Stars, Is.EqualTo(_readBack));
            Assert.That(read.BestCoinsOf(WorldSpec.MeadowId), Is.EqualTo(3));
            Assert.That(read.BestCoinsOf(WorldSpec.CavernId), Is.EqualTo(0));
            Assert.That(read.BestCoinsOf(WorldSpec.TowerId), Is.EqualTo(0));
            Assert.That(read.StageIds, Is.EqualTo(new[] { WorldSpec.CavernId, WorldSpec.MeadowId }));
        }

        [Test]
        public void AnEmptyProgressReadsBackEmpty()
        {
            var read = ProgressJson.Read(ProgressJson.Write(Progress.Empty), _slot, World);

            Assert.That(read.Stars, Is.Empty);
            Assert.That(read.BestCoins, Is.Empty);
        }

        [TestCase("{ \"version\": 2, \"stars\": [], \"bestCoins\": [] }", "version")]
        [TestCase("{ \"stars\": [], \"bestCoins\": [] }", "version")]
        [TestCase("{ \"version\": 1, \"bestCoins\": [] }", "stars")]
        [TestCase("{ \"version\": 1, \"stars\": [\"nowhere\"] }", "stars[0]")]
        [TestCase("{ \"version\": 1, \"stars\": [\"tower.star.top\", \"tower.star.top\"] }", "stars[1]")]
        [TestCase("{ \"version\": 1, \"stars\": [], \"bestCoins\": [{ \"stage\": \"nowhere\", \"coins\": 1 }] }", "bestCoins[0].stage")]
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

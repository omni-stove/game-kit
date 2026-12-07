using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TerrainCatalogTests
    {
        [Test]
        public void TerrainIsFoundByIdInTheOrderGiven()
        {
            var swamp = new TerrainSpec("swamp", moveCost: 3, defense: -1);
            var lava = new TerrainSpec("lava", passable: false);

            var catalog = new TerrainCatalog(new[] { swamp, lava });

            Assert.That(catalog.Terrain, Is.EqualTo(new[] { swamp, lava }));
            Assert.That(catalog.Find("swamp"), Is.SameAs(swamp));
            Assert.That(catalog.Find("lava").Passable, Is.False);
            Assert.That(catalog.Contains("lava"), Is.True);
        }

        [Test]
        public void AnEmptyCatalogHoldsNoTerrain()
        {
            var catalog = new TerrainCatalog(Array.Empty<TerrainSpec>());

            Assert.That(catalog.Terrain, Is.Empty);
            Assert.That(catalog.Contains(TerrainCatalog.PlainId), Is.False);
        }

        [Test]
        public void TheCatalogRefusesNullAndIdsThatRepeatAfterTrimming()
        {
            Assert.Throws<ArgumentNullException>(() => new TerrainCatalog(null));

            var repeated = Assert.Throws<ArgumentException>(() => new TerrainCatalog(new[] { new TerrainSpec("swamp"), new TerrainSpec("\tswamp") }));
            Assert.That(repeated.Message, Does.Contain("'swamp'"));
        }

        [Test]
        public void TheCatalogDoesNotFollowTheGivenSequence()
        {
            var swamp = new TerrainSpec("swamp");
            var given = new List<TerrainSpec> { swamp };

            var catalog = new TerrainCatalog(given);
            given.Add(new TerrainSpec("lava"));

            Assert.That(catalog.Terrain, Is.EqualTo(new[] { swamp }));
            Assert.That(catalog.Contains("lava"), Is.False);
        }

        [Test]
        public void TheDefaultCatalogCoversTheDefaultLegend()
        {
            foreach (var entry in MapSpec.DefaultLegend)
            {
                Assert.That(TerrainCatalog.Default.Contains(entry.Value), Is.True, entry.Value);
            }

            Assert.That(TerrainCatalog.Default.Find(TerrainCatalog.WaterId).Passable, Is.False);
            Assert.That(TerrainCatalog.Default.Find(TerrainCatalog.MountainId).MoveCost, Is.EqualTo(3));
        }
    }
}

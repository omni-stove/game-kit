using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsTerrainCatalogTests
    {
        [Test]
        public void TerrainIsFoundByIdInTheOrderGiven()
        {
            var swamp = new TacticsTerrainSpec("swamp", moveCost: 3, defense: -1);
            var lava = new TacticsTerrainSpec("lava", passable: false);

            var catalog = new TacticsTerrainCatalog(new[] { swamp, lava });

            Assert.That(catalog.Terrain, Is.EqualTo(new[] { swamp, lava }));
            Assert.That(catalog.Find("swamp"), Is.SameAs(swamp));
            Assert.That(catalog.Find("lava").Passable, Is.False);
            Assert.That(catalog.Contains("lava"), Is.True);
        }

        [Test]
        public void IdsAreMatchedExactly()
        {
            var catalog = new TacticsTerrainCatalog(new[] { new TacticsTerrainSpec("swamp") });

            Assert.That(catalog.Contains("Swamp"), Is.False);
            Assert.That(catalog.Contains("swamp "), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("plain")).ParamName, Is.EqualTo("id"));
            Assert.Throws<ArgumentNullException>(() => catalog.Find(null));
        }

        [Test]
        public void AnEmptyCatalogHoldsNoTerrain()
        {
            var catalog = new TacticsTerrainCatalog(Array.Empty<TacticsTerrainSpec>());

            Assert.That(catalog.Terrain, Is.Empty);
            Assert.That(catalog.Contains(TacticsTerrainCatalog.PlainId), Is.False);
        }

        [Test]
        public void TheCatalogRefusesNullAndRepeatedIds()
        {
            Assert.Throws<ArgumentNullException>(() => new TacticsTerrainCatalog(null));
            Assert.Throws<ArgumentException>(() => new TacticsTerrainCatalog(new TacticsTerrainSpec[1]));

            var repeated = Assert.Throws<ArgumentException>(() => new TacticsTerrainCatalog(new[] { new TacticsTerrainSpec("swamp"), new TacticsTerrainSpec("\tswamp") }));
            Assert.That(repeated.Message, Does.Contain("'swamp'"));
        }

        [Test]
        public void TheTerrainCannotBeChangedByReaders()
        {
            var catalog = new TacticsTerrainCatalog(new[] { new TacticsTerrainSpec("swamp") });

            Assert.Throws<NotSupportedException>(() => ((IList<TacticsTerrainSpec>)catalog.Terrain).Clear());
        }

        [Test]
        public void TheDefaultCatalogCoversTheDefaultLegend()
        {
            foreach (var entry in TacticsMapSpec.DefaultLegend)
            {
                Assert.That(TacticsTerrainCatalog.Default.Contains(entry.Value), Is.True, entry.Value);
            }

            Assert.That(TacticsTerrainCatalog.Default.Find(TacticsTerrainCatalog.WaterId).Passable, Is.False);
            Assert.That(TacticsTerrainCatalog.Default.Find(TacticsTerrainCatalog.MountainId).MoveCost, Is.EqualTo(3));
        }
    }
}

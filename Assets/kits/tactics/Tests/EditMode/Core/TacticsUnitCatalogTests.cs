using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsUnitCatalogTests
    {
        [Test]
        public void KindsAreFoundByIdInTheOrderGiven()
        {
            var mage = new TacticsUnitSpec("mage", maxHealth: 12);
            var scout = new TacticsUnitSpec("scout", move: 6);

            var catalog = new TacticsUnitCatalog(new[] { mage, scout });

            Assert.That(catalog.Kinds, Is.EqualTo(new[] { mage, scout }));
            Assert.That(catalog.Find("mage"), Is.SameAs(mage));
            Assert.That(catalog.Find("scout").Move, Is.EqualTo(6));
            Assert.That(catalog.Contains("mage"), Is.True);
        }

        [Test]
        public void IdsAreMatchedExactly()
        {
            var catalog = new TacticsUnitCatalog(new[] { new TacticsUnitSpec("mage") });

            Assert.That(catalog.Contains("Mage"), Is.False, "ids are case sensitive");
            Assert.That(catalog.Contains(" mage"), Is.False, "the lookup does not trim");
            Assert.That(catalog.Contains(string.Empty), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("Mage")).ParamName, Is.EqualTo("id"));
            Assert.Throws<ArgumentNullException>(() => catalog.Find(null));
        }

        [Test]
        public void AnEmptyCatalogHoldsNoKind()
        {
            var catalog = new TacticsUnitCatalog(Array.Empty<TacticsUnitSpec>());

            Assert.That(catalog.Kinds, Is.Empty);
            Assert.That(catalog.Contains(TacticsUnitCatalog.SwordsmanId), Is.False);
        }

        [Test]
        public void TheCatalogRefusesNullAndRepeatedIds()
        {
            Assert.Throws<ArgumentNullException>(() => new TacticsUnitCatalog(null));
            Assert.Throws<ArgumentException>(() => new TacticsUnitCatalog(new TacticsUnitSpec[1]));

            var repeated = Assert.Throws<ArgumentException>(() => new TacticsUnitCatalog(new[] { new TacticsUnitSpec("mage"), new TacticsUnitSpec(" mage ") }));
            Assert.That(repeated.Message, Does.Contain("'mage'"), "ids are compared after trimming");
        }

        [Test]
        public void TheKindsCannotBeChangedByReaders()
        {
            var catalog = new TacticsUnitCatalog(new[] { new TacticsUnitSpec("mage") });

            Assert.Throws<NotSupportedException>(() => ((IList<TacticsUnitSpec>)catalog.Kinds).Add(new TacticsUnitSpec("scout")));
        }

        [Test]
        public void TheDefaultCatalogUsesOnlyTheDefaultAiProfiles()
        {
            var catalog = TacticsUnitCatalog.Default;

            Assert.That(catalog.Kinds, Has.Count.EqualTo(4));
            foreach (var kind in catalog.Kinds)
            {
                Assert.That(TacticsAiCatalog.Default.Contains(kind.AiId), Is.True, kind.Id);
                Assert.That(kind.NameKey, Is.Not.Empty, kind.Id);
                Assert.That(kind.VisualId, Is.Not.Empty, kind.Id);
            }

            Assert.That(catalog.Find(TacticsUnitCatalog.ArcherId).MinRange, Is.EqualTo(2));
        }
    }
}

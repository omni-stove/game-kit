using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class UnitCatalogTests
    {
        [Test]
        public void KindsAreFoundByIdInTheOrderGiven()
        {
            var mage = new UnitSpec("mage", maxHealth: 12);
            var scout = new UnitSpec("scout", move: 6);

            var catalog = new UnitCatalog(new[] { mage, scout });

            Assert.That(catalog.Kinds, Is.EqualTo(new[] { mage, scout }));
            Assert.That(catalog.Find("mage"), Is.SameAs(mage));
            Assert.That(catalog.Find("scout").Move, Is.EqualTo(6));
            Assert.That(catalog.Contains("mage"), Is.True);
        }

        [Test]
        public void IdsAreMatchedExactly()
        {
            var catalog = new UnitCatalog(new[] { new UnitSpec("mage") });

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
            var catalog = new UnitCatalog(Array.Empty<UnitSpec>());

            Assert.That(catalog.Kinds, Is.Empty);
            Assert.That(catalog.Contains(UnitCatalog.SwordsmanId), Is.False);
        }

        [Test]
        public void TheCatalogRefusesNullAndRepeatedIds()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitCatalog(null));
            Assert.Throws<ArgumentException>(() => new UnitCatalog(new UnitSpec[1]));

            var repeated = Assert.Throws<ArgumentException>(() => new UnitCatalog(new[] { new UnitSpec("mage"), new UnitSpec(" mage ") }));
            Assert.That(repeated.Message, Does.Contain("'mage'"), "ids are compared after trimming");
        }

        [Test]
        public void TheKindsCannotBeChangedByReaders()
        {
            var catalog = new UnitCatalog(new[] { new UnitSpec("mage") });

            Assert.Throws<NotSupportedException>(() => ((IList<UnitSpec>)catalog.Kinds).Add(new UnitSpec("scout")));
        }

        [Test]
        public void TheDefaultCatalogUsesOnlyTheDefaultAiProfiles()
        {
            var catalog = UnitCatalog.Default;

            Assert.That(catalog.Kinds, Has.Count.EqualTo(4));
            foreach (var kind in catalog.Kinds)
            {
                Assert.That(AiCatalog.Default.Contains(kind.AiId), Is.True, kind.Id);
                Assert.That(kind.NameKey, Is.Not.Empty, kind.Id);
                Assert.That(kind.VisualId, Is.Not.Empty, kind.Id);
            }

            Assert.That(catalog.Find(UnitCatalog.ArcherId).MinRange, Is.EqualTo(2));
        }
    }
}

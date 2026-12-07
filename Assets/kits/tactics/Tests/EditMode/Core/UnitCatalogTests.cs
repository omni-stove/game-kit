using System;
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
        public void AnEmptyCatalogHoldsNoKind()
        {
            var catalog = new UnitCatalog(Array.Empty<UnitSpec>());

            Assert.That(catalog.Kinds, Is.Empty);
            Assert.That(catalog.Contains(UnitCatalog.SwordsmanId), Is.False);
        }

        [Test]
        public void TheCatalogRefusesNullAndIdsThatRepeatAfterTrimming()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitCatalog(null));

            var repeated = Assert.Throws<ArgumentException>(() => new UnitCatalog(new[] { new UnitSpec("mage"), new UnitSpec(" mage ") }));
            Assert.That(repeated.Message, Does.Contain("'mage'"), "ids are compared after trimming");
        }

        [Test]
        public void AnUnknownIdIsRefusedByFind()
        {
            var catalog = new UnitCatalog(new[] { new UnitSpec("mage") });

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("Mage")).ParamName, Is.EqualTo("id"));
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

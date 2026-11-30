using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class AiCatalogTests
    {
        [Test]
        public void ProfilesAreFoundByIdInTheOrderGiven()
        {
            var coward = new AiSpec("coward", dangerWeight: 4f);
            var berserk = new AiSpec("berserk", dangerWeight: 0f, killWeight: 30f);

            var catalog = new AiCatalog(new[] { coward, berserk });

            Assert.That(catalog.Profiles, Is.EqualTo(new[] { coward, berserk }));
            Assert.That(catalog.Find("coward"), Is.SameAs(coward));
            Assert.That(catalog.Find("berserk").KillWeight, Is.EqualTo(30f));
            Assert.That(catalog.Contains("berserk"), Is.True);
        }

        [Test]
        public void IdsAreMatchedExactly()
        {
            var catalog = new AiCatalog(new[] { new AiSpec("coward") });

            Assert.That(catalog.Contains("COWARD"), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(catalog.Contains(AiCatalog.AggressiveId), Is.False, "a catalog of its own does not carry the defaults");
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find(AiCatalog.AggressiveId)).ParamName, Is.EqualTo("id"));
            Assert.Throws<ArgumentNullException>(() => catalog.Find(null));
        }

        [Test]
        public void AnEmptyCatalogHoldsNoProfile()
        {
            Assert.That(new AiCatalog(Array.Empty<AiSpec>()).Profiles, Is.Empty);
        }

        [Test]
        public void TheCatalogRefusesNullAndRepeatedIds()
        {
            Assert.Throws<ArgumentNullException>(() => new AiCatalog(null));
            Assert.Throws<ArgumentException>(() => new AiCatalog(new AiSpec[1]));

            var repeated = Assert.Throws<ArgumentException>(() => new AiCatalog(new[] { new AiSpec("coward"), new AiSpec("coward ") }));
            Assert.That(repeated.Message, Does.Contain("'coward'"));
        }

        [Test]
        public void TheProfilesCannotBeChangedByReaders()
        {
            var catalog = new AiCatalog(new[] { new AiSpec("coward") });

            Assert.Throws<NotSupportedException>(() => ((IList<AiSpec>)catalog.Profiles).RemoveAt(0));
        }

        [Test]
        public void TheDefaultCatalogHoldsTheDefaultUnitAi()
        {
            Assert.That(AiCatalog.Default.Contains(UnitSpec.DefaultAiId), Is.True);
            Assert.That(AiCatalog.Default.Find(AiCatalog.DefensiveId).WaitUntilInRange, Is.True);
            Assert.That(AiCatalog.Default.Find(AiCatalog.AggressiveId).WaitUntilInRange, Is.False);
        }
    }
}

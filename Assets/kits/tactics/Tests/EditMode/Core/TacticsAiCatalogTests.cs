using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsAiCatalogTests
    {
        [Test]
        public void ProfilesAreFoundByIdInTheOrderGiven()
        {
            var coward = new TacticsAiSpec("coward", dangerWeight: 4f);
            var berserk = new TacticsAiSpec("berserk", dangerWeight: 0f, killWeight: 30f);

            var catalog = new TacticsAiCatalog(new[] { coward, berserk });

            Assert.That(catalog.Profiles, Is.EqualTo(new[] { coward, berserk }));
            Assert.That(catalog.Find("coward"), Is.SameAs(coward));
            Assert.That(catalog.Find("berserk").KillWeight, Is.EqualTo(30f));
            Assert.That(catalog.Contains("berserk"), Is.True);
        }

        [Test]
        public void IdsAreMatchedExactly()
        {
            var catalog = new TacticsAiCatalog(new[] { new TacticsAiSpec("coward") });

            Assert.That(catalog.Contains("COWARD"), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(catalog.Contains(TacticsAiCatalog.AggressiveId), Is.False, "a catalog of its own does not carry the defaults");
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find(TacticsAiCatalog.AggressiveId)).ParamName, Is.EqualTo("id"));
            Assert.Throws<ArgumentNullException>(() => catalog.Find(null));
        }

        [Test]
        public void AnEmptyCatalogHoldsNoProfile()
        {
            Assert.That(new TacticsAiCatalog(Array.Empty<TacticsAiSpec>()).Profiles, Is.Empty);
        }

        [Test]
        public void TheCatalogRefusesNullAndRepeatedIds()
        {
            Assert.Throws<ArgumentNullException>(() => new TacticsAiCatalog(null));
            Assert.Throws<ArgumentException>(() => new TacticsAiCatalog(new TacticsAiSpec[1]));

            var repeated = Assert.Throws<ArgumentException>(() => new TacticsAiCatalog(new[] { new TacticsAiSpec("coward"), new TacticsAiSpec("coward ") }));
            Assert.That(repeated.Message, Does.Contain("'coward'"));
        }

        [Test]
        public void TheProfilesCannotBeChangedByReaders()
        {
            var catalog = new TacticsAiCatalog(new[] { new TacticsAiSpec("coward") });

            Assert.Throws<NotSupportedException>(() => ((IList<TacticsAiSpec>)catalog.Profiles).RemoveAt(0));
        }

        [Test]
        public void TheDefaultCatalogHoldsTheDefaultUnitAi()
        {
            Assert.That(TacticsAiCatalog.Default.Contains(TacticsUnitSpec.DefaultAiId), Is.True);
            Assert.That(TacticsAiCatalog.Default.Find(TacticsAiCatalog.DefensiveId).WaitUntilInRange, Is.True);
            Assert.That(TacticsAiCatalog.Default.Find(TacticsAiCatalog.AggressiveId).WaitUntilInRange, Is.False);
        }
    }
}

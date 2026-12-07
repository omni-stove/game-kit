using System;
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
        public void ACatalogOfItsOwnDoesNotCarryTheDefaults()
        {
            var catalog = new AiCatalog(new[] { new AiSpec("coward") });

            Assert.That(catalog.Contains(AiCatalog.AggressiveId), Is.False);
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find(AiCatalog.AggressiveId)).ParamName, Is.EqualTo("id"));
        }

        [Test]
        public void AnEmptyCatalogHoldsNoProfile()
        {
            Assert.That(new AiCatalog(Array.Empty<AiSpec>()).Profiles, Is.Empty);
        }

        [Test]
        public void TheCatalogRefusesNullAndIdsThatRepeatAfterTrimming()
        {
            Assert.Throws<ArgumentNullException>(() => new AiCatalog(null));

            var repeated = Assert.Throws<ArgumentException>(() => new AiCatalog(new[] { new AiSpec("coward"), new AiSpec("coward ") }));
            Assert.That(repeated.Message, Does.Contain("'coward'"));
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

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class StorySaveLogTests
    {
        [Test]
        public void RefusalsNameTheSlotAndTheReason()
        {
            Assert.That(StorySaveLog.SaveRefused("[Rpg]", 2, "disk full"), Is.EqualTo("[Rpg] could not save to slot 2: disk full"));
            Assert.That(StorySaveLog.LoadRefused("[Adv]", 3, StorySaveLog.EmptySlot), Is.EqualTo("[Adv] could not load slot 3: the slot is empty"));
            Assert.That(StorySaveLog.NoStorage, Is.EqualTo("no save storage is in use"));
        }

        [Test]
        public void AnEmptySlotAndABrokenSlotGiveDifferentReasons()
        {
            Assert.That(StorySaveLog.WhyNotLoaded(StorySaveSlot.Empty(1)), Is.EqualTo("the slot is empty"));
            Assert.That(StorySaveLog.WhyNotLoaded(StorySaveSlot.Corrupt(1, "savedAtUtc is not a date")), Is.EqualTo("savedAtUtc is not a date"));
        }

        [Test]
        public void ASlotWithASaveHasNoReason()
        {
            var found = StorySaveSlot.Found(1, new StorySaveSlotHeader(new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc), "ch1"), "{}");

            Assert.Throws<ArgumentException>(() => StorySaveLog.WhyNotLoaded(found));
            Assert.Throws<ArgumentNullException>(() => StorySaveLog.WhyNotLoaded(null));
        }

        [Test]
        public void EveryLineNeedsATag()
        {
            Assert.Throws<ArgumentNullException>(() => StorySaveLog.SaveRefused(null, 1, "broken"));
            Assert.Throws<ArgumentNullException>(() => StorySaveLog.LoadRefused(null, 1, "broken"));
        }
    }
}

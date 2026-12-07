using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class StorySaveKeysTests
    {
        [Test]
        public void ANewTableStartsWithTheKitDefaults()
        {
            var keys = new KitKeys().Story;

            Assert.That(keys.Title, Is.EqualTo("kit.title"));
            Assert.That(keys.NewGame, Is.EqualTo("kit.newGame"));
            Assert.That(keys.Continue, Is.EqualTo("kit.continue"));
            Assert.That(keys.Save, Is.EqualTo("kit.save"));
            Assert.That(keys.Load, Is.EqualTo("kit.load"));
            Assert.That(keys.ToTitle, Is.EqualTo("kit.toTitle"));
            Assert.That(keys.Slot, Is.EqualTo("kit.slot"));
            Assert.That(keys.EmptySlot, Is.EqualTo("kit.slot.empty"));
            Assert.That(keys.BrokenSlot, Is.EqualTo("kit.slot.broken"));
            Assert.That(keys.Cleared, Is.EqualTo("kit.cleared"));
        }

        [Test]
        public void AnEmptyFieldFallsBackToTheKitDefault()
        {
            var keys = new KitKeys("game.title", string.Empty, null);

            Assert.That(keys.Title, Is.EqualTo("game.title"));
            Assert.That(keys.NewGame, Is.EqualTo("kit.newGame"));
            Assert.That(keys.Continue, Is.EqualTo("kit.continue"));
            Assert.That(keys.Story.Title, Is.EqualTo("game.title"));
            Assert.That(keys.Story.NewGame, Is.EqualTo("kit.newGame"));
        }

        [Test]
        public void TheTableNeedsDefaults()
        {
            Assert.Throws<ArgumentNullException>(() => new KitKeys((StorySaveKeySet)null));
        }

        private sealed class KitKeys : StorySaveKeys
        {
            private static readonly StorySaveKeySet _defaults = new StorySaveKeySet(
                "kit.title",
                "kit.newGame",
                "kit.continue",
                "kit.save",
                "kit.load",
                "kit.toTitle",
                "kit.slot",
                "kit.slot.empty",
                "kit.slot.broken",
                "kit.cleared");

            public KitKeys()
                : base(_defaults)
            {
            }

            public KitKeys(StorySaveKeySet defaults)
                : base(defaults)
            {
            }

            public KitKeys(string title, string newGame, string continueGame)
                : base(title, newGame, continueGame, null, null, null, null, null, null, null)
            {
            }

            protected override StorySaveKeySet Defaults => _defaults;
        }
    }
}

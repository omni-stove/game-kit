using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StorySaveSlotListTests
    {
        private static readonly DateTime _savedAt = new DateTime(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

        private static readonly string[] _allSlots = { "1", "2", "3" };

        private static readonly string[] _savedSlots = { "2" };

        private static readonly StorySaveKeySet _keys = new StorySaveKeySet(
            "test.title",
            "test.newGame",
            "test.continue",
            "test.save",
            "test.load",
            "test.toTitle",
            "test.slot",
            "test.slot.empty",
            "test.slot.broken",
            "test.cleared");

        private static readonly TextLookup _text = new TextLookup(() => new StringTable(new Dictionary<string, string>
        {
            ["test.slot"] = "{0}: {1}",
            ["test.slot.empty"] = "{0}: -",
            ["test.slot.broken"] = "{0}: ?",
            ["map.village"] = "Village",
        }));

        [Test]
        public void TheSaveListHasEverySlotAndTheLoadListOnlyTheSavedOnes()
        {
            var saves = ThreeSlots(out _);
            saves.Save(2, "village", "{}", _savedAt);
            var list = new StorySaveSlotList();

            Assert.That(list.Read(saves, false), Is.EqualTo(_allSlots));
            Assert.That(list.Read(saves, true), Is.EqualTo(_savedSlots));
            Assert.That(list.Slots.Count, Is.EqualTo(3), "every slot is read even when only the saved ones are rows");
        }

        [Test]
        public void WithoutStorageThereAreNoRows()
        {
            var list = new StorySaveSlotList();

            Assert.That(list.Read(null, false), Is.Empty);
            Assert.That(list.Slots, Is.Empty);
            Assert.That(StorySaveSlotList.AnySaved(null), Is.False);
        }

        [Test]
        public void TheRowsShowTheNameTheGameGivesAndTheEmptyAndBrokenSlots()
        {
            var saves = ThreeSlots(out var storage);
            saves.Save(1, "village", "{}", _savedAt);
            storage.Write(saves.SlotName(3), "{not json");
            var list = new StorySaveSlotList();
            list.Read(saves, false);

            Func<string, string> name = id => id == "village" ? _text.Get("map.village") : null;

            Assert.That(list.Text(1, _text, _keys, name), Is.EqualTo("1: Village"));
            Assert.That(list.Text("2", _text, _keys, name), Is.EqualTo("2: -"));
            Assert.That(list.Text(3, _text, _keys, name), Is.EqualTo("3: ?"));
        }

        [Test]
        public void ASaveWhoseNameIsUnknownShowsItsChapterId()
        {
            var saves = ThreeSlots(out _);
            saves.Save(1, "cellar", "{}", _savedAt);
            var list = new StorySaveSlotList();
            list.Read(saves, true);

            Assert.That(list.Text(1, _text, _keys, _ => null), Is.EqualTo("1: cellar"));
        }

        [Test]
        public void ASlotThatWasNotReadShowsAsEmpty()
        {
            var list = new StorySaveSlotList();

            Assert.That(list.Find(1), Is.Null);
            Assert.That(list.Text(1, _text, _keys, _ => null), Is.EqualTo("1: -"));
        }

        [Test]
        public void TheRowsAreReadOnceUntilTheListIsReadAgain()
        {
            var saves = ThreeSlots(out _);
            var list = new StorySaveSlotList();
            list.Read(saves, false);
            saves.Save(1, "village", "{}", _savedAt);

            Assert.That(list.Find(1).HasSave, Is.False);
            Assert.That(StorySaveSlotList.AnySaved(saves), Is.True);

            list.Read(saves, false);
            Assert.That(list.Find(1).HasSave, Is.True);
        }

        [Test]
        public void TheRowIdIsTheSlotNumber()
        {
            Assert.That(StorySaveSlotList.IdOf(12), Is.EqualTo("12"));
            Assert.That(StorySaveSlotList.NumberOf("12"), Is.EqualTo(12));
            Assert.Throws<FormatException>(() => StorySaveSlotList.NumberOf("-1"));
            Assert.Throws<ArgumentNullException>(() => StorySaveSlotList.NumberOf(null));
        }

        [Test]
        public void TheTextNeedsTheLookupTheKeysAndTheNames()
        {
            var list = new StorySaveSlotList();

            Assert.Throws<ArgumentNullException>(() => list.Text(1, null, _keys, _ => null));
            Assert.Throws<ArgumentNullException>(() => list.Text(1, _text, null, _ => null));
            Assert.Throws<ArgumentNullException>(() => list.Text(1, _text, _keys, null));
        }

        [Test]
        public void TheKeySetHoldsEveryKey()
        {
            Assert.That(_keys.Title, Is.EqualTo("test.title"));
            Assert.That(_keys.NewGame, Is.EqualTo("test.newGame"));
            Assert.That(_keys.Continue, Is.EqualTo("test.continue"));
            Assert.That(_keys.Save, Is.EqualTo("test.save"));
            Assert.That(_keys.Load, Is.EqualTo("test.load"));
            Assert.That(_keys.ToTitle, Is.EqualTo("test.toTitle"));
            Assert.That(_keys.Slot, Is.EqualTo("test.slot"));
            Assert.That(_keys.EmptySlot, Is.EqualTo("test.slot.empty"));
            Assert.That(_keys.BrokenSlot, Is.EqualTo("test.slot.broken"));
            Assert.That(_keys.Cleared, Is.EqualTo("test.cleared"));
        }

        [Test]
        public void TheKeySetRefusesAMissingKey()
        {
            Assert.Throws<ArgumentException>(() => new StorySaveKeySet("t", "n", "c", "s", "l", "b", string.Empty, "e", "x", "d"));
            Assert.Throws<ArgumentNullException>(() => new StorySaveKeySet(null, "n", "c", "s", "l", "b", "o", "e", "x", "d"));
        }

        private static StorySaveSlots ThreeSlots(out Storage storage)
        {
            storage = new Storage();
            return new StorySaveSlots(storage, StorySaveSlotJson.Parse("{\"slotCount\": 3}", "test"));
        }

        private sealed class Storage : ISaveStorage
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return _texts.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                _texts[slot] = text;
            }

            public void Delete(string slot)
            {
                _texts.Remove(slot);
            }
        }
    }
}

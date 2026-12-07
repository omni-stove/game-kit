using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StorySaveSlotsTests
    {
        private const string _gameData = "{\"flags\": {\"foundKnife\": 1}, \"evidence\": [\"knife\", \"letter\"], \"trust\": 0.75}";

        private static readonly DateTime _savedAt = new DateTime(2026, 12, 6, 10, 30, 15, DateTimeKind.Utc);

        private static readonly string[] _threeSlots = { "adv-1", "adv-2", "adv-3" };

        [Test]
        public void ASavedSlotLoadsBackItsHeaderAndTheGameData()
        {
            var storage = new Storage();
            var slots = new StorySaveSlots(storage);

            slots.Save(2, "chapter.cellar", _gameData, _savedAt);
            var loaded = slots.Load(2);

            Assert.That(loaded.Status, Is.EqualTo(StorySaveSlotStatus.Found));
            Assert.That(loaded.Number, Is.EqualTo(2));
            Assert.That(loaded.Header.ChapterId, Is.EqualTo("chapter.cellar"));
            Assert.That(loaded.Header.SavedAtUtc, Is.EqualTo(_savedAt));
            Assert.That(loaded.Header.SavedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(loaded.Data, Is.EqualTo(_gameData));
            Assert.That(storage.Slots, Is.EqualTo(new List<string> { StorySaveSlotSpec.DefaultSlotPrefix + "2" }));
        }

        [Test]
        public void SavingAgainOverwritesTheSlot()
        {
            var slots = new StorySaveSlots(new Storage());
            slots.Save(1, "chapter.1", "{}", _savedAt);

            slots.Save(1, "chapter.2", "[1, 2]", _savedAt.AddHours(1));

            Assert.That(slots.Load(1).Header.ChapterId, Is.EqualTo("chapter.2"));
            Assert.That(slots.Load(1).Data, Is.EqualTo("[1, 2]"));
        }

        [Test]
        public void AnUnusedSlotIsEmpty()
        {
            var slot = new StorySaveSlots(new Storage()).Load(5);

            Assert.That(slot.Status, Is.EqualTo(StorySaveSlotStatus.Empty));
            Assert.That(slot.HasSave, Is.False);
            Assert.That(slot.Data, Is.Null);
        }

        [Test]
        public void ABrokenSlotIsCorruptWithoutThrowing()
        {
            var storage = new Storage();
            var slots = new StorySaveSlots(storage);
            storage.Write(slots.SlotName(3), "{\"version\":1,\"savedAtUtc\":\"yesterday\",\"chapterId\":\"\",\"data\":\"{}\"}");

            var slot = slots.Load(3);

            Assert.That(slot.Status, Is.EqualTo(StorySaveSlotStatus.Corrupt));
            Assert.That(slot.Problem, Does.Contain("savedAtUtc"));
        }

        [Test]
        public void GameDataThatIsNotJsonIsRefusedAndNothingIsWritten()
        {
            var storage = new Storage();
            var slots = new StorySaveSlots(storage);

            Assert.Throws<ArgumentException>(() => slots.Save(1, "chapter.1", "{not json", _savedAt));
            Assert.That(storage.Slots, Is.Empty);
        }

        [Test]
        public void ALocalTimeIsRefused()
        {
            var slots = new StorySaveSlots(new Storage());

            Assert.Throws<ArgumentException>(() => slots.Save(1, "chapter.1", "{}", new DateTime(2026, 12, 6, 10, 30, 0, DateTimeKind.Local)));
        }

        [TestCase(0)]
        [TestCase(StorySaveSlotSpec.DefaultSlotCount + 1)]
        public void ANumberOutsideTheSlotsIsRefused(int number)
        {
            var slots = new StorySaveSlots(new Storage());

            Assert.Throws<ArgumentOutOfRangeException>(() => slots.SlotName(number));
            Assert.That(slots.IsValidNumber(number), Is.False);
        }

        [Test]
        public void TheSlotCountAndPrefixComeFromTheJson()
        {
            var spec = StorySaveSlotJson.Parse("{\"slotCount\": 3, \"slotPrefix\": \"adv-\"}", "story-save-slots.json");
            var slots = new StorySaveSlots(new Storage(), spec);

            Assert.That(Enumerable.Range(1, 3).Select(slots.SlotName).ToArray(), Is.EqualTo(_threeSlots));
            Assert.That(slots.LoadAll().Count, Is.EqualTo(3));
        }

        [Test]
        public void APrefixThatCannotBeAFileNameIsRefusedWithItsItem()
        {
            var e = Assert.Throws<TuningJsonException>(() => StorySaveSlotJson.Parse("{\"slotPrefix\": \"../save\"}", "story-save-slots.json"));

            Assert.That(e.Item, Is.EqualTo(StorySaveSlotJson.SlotPrefixItem));
        }

        [Test]
        public void APrefixWhoseSlotsLookLikeBackupGenerationsIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new StorySaveSlotSpec(30, "save-backup"));
            Assert.Throws<ArgumentException>(() => new StorySaveSlotSpec(9, "save-backup1"));
            Assert.That(new StorySaveSlotSpec(30, "save-backup-").SlotPrefix, Is.EqualTo("save-backup-"));
        }

        [Test]
        public void TheLatestSaveIsTheNewestOne()
        {
            var slots = new StorySaveSlots(new Storage(), new StorySaveSlotSpec(4));
            slots.Save(1, "chapter.1", "{}", _savedAt);
            slots.Save(3, "chapter.3", "{}", _savedAt.AddMinutes(5));
            slots.Save(2, "chapter.2", "{}", _savedAt.AddMinutes(1));

            Assert.That(slots.Latest().Number, Is.EqualTo(3));
        }

        [Test]
        public void DeletingEmptiesTheSlot()
        {
            var slots = new StorySaveSlots(new Storage());
            slots.Save(1, "chapter.1", "{}", _savedAt);

            slots.Delete(1);

            Assert.That(slots.Load(1).Status, Is.EqualTo(StorySaveSlotStatus.Empty));
            Assert.That(slots.Latest(), Is.Null);
        }

        private sealed class Storage : ISaveStorage
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>(StringComparer.Ordinal);

            public List<string> Slots => _texts.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();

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

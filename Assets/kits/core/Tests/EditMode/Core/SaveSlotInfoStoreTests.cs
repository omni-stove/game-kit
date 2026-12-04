using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveSlotInfoStoreTests
    {
        private static readonly DateTime _savedAt = new DateTime(2026, 12, 4, 10, 30, 0, DateTimeKind.Utc);

        private static readonly string[] _bodyAndInfoSlots = { "slot-1", "slot-1.info" };

        private static readonly string[] _bodySlotOnly = { "slot-1" };

        [Test]
        public void WritesBesideTheBodySlotWithoutTouchingIt()
        {
            var storage = new Storage();
            storage.Slots["slot-1"] = "{\"body\":true}";

            SaveSlotInfoStore.Write(storage, "slot-1", new SaveSlotInfo(_savedAt, 90, "location.town"));

            Assert.That(storage.Slots.Keys, Is.EquivalentTo(_bodyAndInfoSlots));
            Assert.That(storage.Slots["slot-1"], Is.EqualTo("{\"body\":true}"));
            Assert.That(
                storage.Slots["slot-1.info"],
                Is.EqualTo("{\"version\":1,\"savedAtUtc\":\"2026-12-04T10:30:00.0000000Z\",\"playTimeSeconds\":90,\"locationKey\":\"location.town\",\"thumbnailPng\":\"\"}"));
        }

        [Test]
        public void ReadsBackWhatWasWritten()
        {
            var storage = new Storage();
            SaveSlotInfoStore.Write(storage, "slot-1", new SaveSlotInfo(_savedAt, 90, "location.town"));

            var read = SaveSlotInfoStore.Read(storage, "slot-1");

            Assert.That(read.Status, Is.EqualTo(SaveSlotInfoReadStatus.Read));
            Assert.That(read.Error, Is.Null);
            Assert.That(read.Info.SavedAtUtc, Is.EqualTo(_savedAt));
            Assert.That(read.Info.PlayTimeSeconds, Is.EqualTo(90));
            Assert.That(read.Info.LocationKey, Is.EqualTo("location.town"));
        }

        [Test]
        public void AMissingSlotIsMissing()
        {
            var read = SaveSlotInfoStore.Read(new Storage(), "slot-1");

            Assert.That(read.Status, Is.EqualTo(SaveSlotInfoReadStatus.Missing));
            Assert.That(read.Info, Is.Null);
        }

        [Test]
        public void BrokenDataIsCorruptAndNotThrown()
        {
            var storage = new Storage();
            storage.Slots["slot-1.info"] = "{\"version\":1";

            var read = SaveSlotInfoStore.Read(storage, "slot-1");

            Assert.That(read.Status, Is.EqualTo(SaveSlotInfoReadStatus.Corrupt));
            Assert.That(read.Info, Is.Null);
            Assert.That(read.Error, Does.StartWith("invalid save data"));
        }

        [Test]
        public void DeletesOnlyTheInfoSlot()
        {
            var storage = new Storage();
            storage.Slots["slot-1"] = "{}";
            SaveSlotInfoStore.Write(storage, "slot-1", new SaveSlotInfo(_savedAt, 1, string.Empty));

            SaveSlotInfoStore.Delete(storage, "slot-1");

            Assert.That(storage.Slots.Keys, Is.EquivalentTo(_bodySlotOnly));
        }

        [Test]
        public void RefusesABadSlotOrMissingArguments()
        {
            var storage = new Storage();
            var info = new SaveSlotInfo(_savedAt, 1, string.Empty);

            Assert.Throws<ArgumentException>(() => SaveSlotInfoStore.Write(storage, "../x", info));
            Assert.Throws<ArgumentException>(() => SaveSlotInfoStore.Read(storage, "a.b"));
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoStore.Write(null, "slot-1", info));
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoStore.Write(storage, "slot-1", null));
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoStore.Read(null, "slot-1"));
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoStore.Delete(null, "slot-1"));
            Assert.That(storage.Slots, Is.Empty);
        }

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Slots = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Slots[slot] = text;
            }

            public void Delete(string slot)
            {
                Slots.Remove(slot);
            }
        }
    }
}

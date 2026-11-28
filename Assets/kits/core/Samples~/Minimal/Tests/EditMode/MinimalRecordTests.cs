using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalRecordTests
    {
        [Test]
        public void AWinCountsThePlayTheWinAndTheBestTime()
        {
            var record = MinimalRecord.Empty.WithPlay(MinimalOutcome.Won, 12.3456d, 3);

            Assert.That(record.Plays, Is.EqualTo(1));
            Assert.That(record.Wins, Is.EqualTo(1));
            Assert.That(record.Trophies, Is.EqualTo(3));
            Assert.That(record.BestClearMilliseconds, Is.EqualTo(12346L));
        }

        [Test]
        public void ASlowerWinKeepsTheBestTimeAndAFasterOneReplacesIt()
        {
            var record = MinimalRecord.Empty.WithPlay(MinimalOutcome.Won, 20d, 3);

            Assert.That(record.WithPlay(MinimalOutcome.Won, 30d, 3).BestClearMilliseconds, Is.EqualTo(20000L));
            Assert.That(record.WithPlay(MinimalOutcome.Won, 10d, 3).BestClearMilliseconds, Is.EqualTo(10000L));
        }

        [TestCase(MinimalOutcome.TimeUp)]
        [TestCase(MinimalOutcome.Died)]
        public void ALossCountsOnlyThePlayAndTheTrophies(MinimalOutcome outcome)
        {
            var record = MinimalRecord.Empty.WithPlay(outcome, 50d, 1);

            Assert.That(record.Plays, Is.EqualTo(1));
            Assert.That(record.Wins, Is.Zero);
            Assert.That(record.Trophies, Is.EqualTo(1));
            Assert.That(record.BestClearMilliseconds, Is.Null);
        }

        [Test]
        public void RefusesAPlayThatHasNotEnded()
        {
            Assert.Throws<ArgumentException>(() => MinimalRecord.Empty.WithPlay(MinimalOutcome.None, 1d, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => MinimalRecord.Empty.WithPlay(MinimalOutcome.Won, -1d, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => MinimalRecord.Empty.WithPlay(MinimalOutcome.Won, 1d, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MinimalRecord(1, 2, 0, null));
        }

        [Test]
        public void TheJsonReadsBackTheSame()
        {
            var record = new MinimalRecord(5, 2, 11, 45678L);

            var json = record.ToJson();
            var read = MinimalRecord.FromJson(json);

            Assert.That(json, Is.EqualTo("{\"version\":1,\"plays\":5,\"wins\":2,\"trophies\":11,\"bestClearMilliseconds\":45678}"));
            Assert.That(read.Plays, Is.EqualTo(5));
            Assert.That(read.Wins, Is.EqualTo(2));
            Assert.That(read.Trophies, Is.EqualTo(11));
            Assert.That(read.BestClearMilliseconds, Is.EqualTo(45678L));
            Assert.That(MinimalRecord.FromJson(MinimalRecord.Empty.ToJson()).BestClearMilliseconds, Is.Null);
        }

        [TestCase("")]
        [TestCase("[]")]
        [TestCase("{\"version\":2,\"plays\":0,\"wins\":0,\"trophies\":0}")]
        [TestCase("{\"plays\":0,\"wins\":0,\"trophies\":0}")]
        [TestCase("{\"version\":1,\"wins\":0,\"trophies\":0}")]
        [TestCase("{\"version\":1,\"plays\":1,\"wins\":2,\"trophies\":0}")]
        [TestCase("{\"version\":1,\"plays\":\"1\",\"wins\":0,\"trophies\":0}")]
        [TestCase("{\"version\":1,\"plays\":1.5,\"wins\":0,\"trophies\":0}")]
        [TestCase("{\"version\":1,\"plays\":99999999999,\"wins\":0,\"trophies\":0}")]
        public void RefusesABrokenSave(string json)
        {
            Assert.Throws<FormatException>(() => MinimalRecord.FromJson(json));
        }

        [Test]
        public void TheStoreStartsEmptyWithoutASave()
        {
            var store = new MinimalRecordStore(new MemoryStorage());

            Assert.That(store.Load(), Is.SameAs(MinimalRecord.Empty));
            Assert.That(store.Slot, Is.EqualTo(MinimalRecordStore.DefaultSlot));
        }

        [Test]
        public void TheStoreSavesAndLoadsTheRecord()
        {
            var storage = new MemoryStorage();
            var store = new MinimalRecordStore(storage, "slot");

            store.Save(new MinimalRecord(3, 1, 4, 9000L));

            Assert.That(storage.Slots.ContainsKey("slot"), Is.True);
            var loaded = new MinimalRecordStore(storage, "slot").Load();
            Assert.That(loaded.Plays, Is.EqualTo(3));
            Assert.That(loaded.BestClearMilliseconds, Is.EqualTo(9000L));

            store.Delete();
            Assert.That(storage.Slots.ContainsKey("slot"), Is.False);
        }

        [Test]
        public void ABrokenSaveIsWarnedAboutAndStartsEmpty()
        {
            var storage = new MemoryStorage();
            storage.Slots["slot"] = "{ not json";
            var warnings = new List<string>();

            var loaded = new MinimalRecordStore(storage, "slot", warnings.Add).Load();

            Assert.That(loaded, Is.SameAs(MinimalRecord.Empty));
            Assert.That(warnings, Has.Count.EqualTo(1));
            Assert.That(warnings[0], Does.Contain("slot"));
        }

        [Test]
        public void TheStoreRefusesNoStorageOrNoSlot()
        {
            Assert.Throws<ArgumentNullException>(() => new MinimalRecordStore(null));
            Assert.Throws<ArgumentException>(() => new MinimalRecordStore(new MemoryStorage(), " "));
            Assert.Throws<ArgumentNullException>(() => new MinimalRecordStore(new MemoryStorage()).Save(null));
        }

        [Test]
        public void TheRecordIsKeptInAFileThroughTheRuntimeStorage()
        {
            var folder = Path.Combine(Path.GetTempPath(), "GameKitMinimalTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new MinimalRecordStore(new FileSaveStorage(folder));
                store.Save(MinimalRecord.Empty.WithPlay(MinimalOutcome.Won, 8d, 3));

                Assert.That(File.Exists(Path.Combine(folder, MinimalRecordStore.DefaultSlot + FileSaveStorage.FileExtension)), Is.True);
                var loaded = new MinimalRecordStore(new FileSaveStorage(folder)).Load();
                Assert.That(loaded.Wins, Is.EqualTo(1));
                Assert.That(loaded.BestClearMilliseconds, Is.EqualTo(8000L));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>();

            public bool TryRead(string slot, out string text) => Slots.TryGetValue(slot, out text);

            public void Write(string slot, string text) => Slots[slot] = text;

            public void Delete(string slot) => Slots.Remove(slot);
        }
    }
}

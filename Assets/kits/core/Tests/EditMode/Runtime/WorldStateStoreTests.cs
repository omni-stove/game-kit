using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class WorldStateStoreTests
    {
        [Test]
        public void TheDefaultSlotIsAFileNameTheFileStorageAccepts()
        {
            Assert.DoesNotThrow(() => FileSaveStorage.ValidateSlot(WorldStateLedger.DefaultSlot));
            Assert.That(new WorldStateStore(new MemoryStorage()).Slot, Is.EqualTo("world-state"));
        }

        [TestCase("../world")]
        [TestCase("saves/world")]
        [TestCase("saves\\world")]
        [TestCase("world..state")]
        [TestCase("")]
        public void RefusesASlotTheFileStorageWouldRefuse(string slot)
        {
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => new WorldStateStore(new MemoryStorage(), slot));
        }

        [Test]
        public void StartsEmptyWithoutASave()
        {
            var store = new WorldStateStore(new MemoryStorage());

            Assert.That(store.WorldState.Count, Is.EqualTo(0));
        }

        [Test]
        public void SavesTheLedgerToItsSlotAndReadsItBack()
        {
            var storage = new MemoryStorage();
            var store = new WorldStateStore(storage);
            store.WorldState.Set("castle", "door-1", "open");

            store.Save();

            Assert.That(storage.Slots["world-state"], Is.EqualTo("{\"version\":1,\"entries\":[{\"scene\":\"castle\",\"id\":\"door-1\",\"state\":\"open\"}]}"));
            var reloaded = new WorldStateStore(storage);
            Assert.That(reloaded.WorldState.TryGet("castle", "door-1", out var state), Is.True);
            Assert.That(state, Is.EqualTo("open"));
        }

        [Test]
        public void ReloadingKeepsTheSameLedgerForBoundObjects()
        {
            var storage = new MemoryStorage();
            var store = new WorldStateStore(storage);
            var ledger = store.WorldState;
            storage.Slots["world-state"] = "{\"version\":1,\"entries\":[{\"scene\":\"castle\",\"id\":\"door-1\",\"state\":\"open\"}]}";

            store.Reload();

            Assert.That(store.WorldState, Is.SameAs(ledger));
            Assert.That(ledger.Count, Is.EqualTo(1));
        }

        [TestCase("{\"version\":2,\"entries\":[]}", "unsupported world state version 2")]
        [TestCase("{\"version\":1", "invalid save data")]
        public void AnUnreadableSaveStartsEmptyWithAWarningAndIsKept(string text, string reason)
        {
            var storage = new MemoryStorage();
            storage.Slots["world-state"] = text;
            var warnings = new List<string>();

            var store = new WorldStateStore(storage, warn: warnings.Add);

            Assert.That(store.WorldState.Count, Is.EqualTo(0));
            Assert.That(warnings, Has.Count.EqualTo(1));
            Assert.That(warnings[0], Does.StartWith("[Save] ワールドの状態のセーブ slot=world-state を読めないため、記録無しとして始めます: "));
            Assert.That(warnings[0], Does.Contain(reason));
            Assert.That(storage.Slots["world-state"], Is.EqualTo(text));
        }

        [Test]
        public void AFailedWriteLeavesThePreviousSave()
        {
            var storage = new MemoryStorage();
            storage.Slots["world-state"] = "{\"version\":1,\"entries\":[]}";
            var store = new WorldStateStore(storage);
            store.WorldState.Set("castle", "door-1", "open");
            storage.FailWrites = true;

            Assert.Throws<IOException>(() => store.Save());
            Assert.That(storage.Slots["world-state"], Is.EqualTo("{\"version\":1,\"entries\":[]}"));
        }

        [Test]
        public void DeletingClearsTheSlotAndTheLedger()
        {
            var storage = new MemoryStorage();
            var store = new WorldStateStore(storage);
            store.WorldState.Set("castle", "door-1", "open");
            store.Save();

            store.Delete();

            Assert.That(storage.Slots.ContainsKey("world-state"), Is.False);
            Assert.That(store.WorldState.Count, Is.EqualTo(0));
        }

        [Test]
        public void UsesTheGivenSlot()
        {
            var storage = new MemoryStorage();
            var store = new WorldStateStore(storage, "world-state-2");
            store.WorldState.Set("castle", "door-1", "open");

            store.Save();

            Assert.That(storage.Slots.Keys, Is.EquivalentTo(new[] { "world-state-2" }));
        }

        [Test]
        public void NeedsAStorage()
        {
            Assert.Throws<ArgumentNullException>(() => new WorldStateStore(null));
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>();

            public bool FailWrites { get; set; }

            public bool TryRead(string slot, out string text) => Slots.TryGetValue(slot, out text);

            public void Write(string slot, string text)
            {
                if (FailWrites)
                {
                    throw new IOException("disk full");
                }

                Slots[slot] = text;
            }

            public void Delete(string slot) => Slots.Remove(slot);
        }
    }
}

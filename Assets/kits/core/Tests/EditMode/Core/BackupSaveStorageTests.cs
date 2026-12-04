using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BackupSaveStorageTests
    {
        private const string _slot = "profile";
        private const string _broken = "broken";
        private static readonly string[] _onlyOther = { "other" };

        private MemoryStorage _inner;
        private List<string> _logs;

        [SetUp]
        public void SetUp()
        {
            _inner = new MemoryStorage();
            _logs = new List<string>();
        }

        [Test]
        public void GenerationSlotsAreNumberedAfterTheSlot()
        {
            Assert.That(BackupSaveStorage.GenerationSlot(_slot, 1), Is.EqualTo("profile-backup1"));
            Assert.That(BackupSaveStorage.GenerationSlot("a.", 12), Is.EqualTo("a.-backup12"));
            Assert.Throws<ArgumentOutOfRangeException>(() => BackupSaveStorage.GenerationSlot(_slot, 0));
            Assert.Throws<ArgumentNullException>(() => BackupSaveStorage.GenerationSlot(null, 1));
            Assert.Throws<ArgumentException>(() => BackupSaveStorage.GenerationSlot(" ", 1));
        }

        [TestCase("profile-backup1", "profile", 1)]
        [TestCase("campaign-Campaign01-backup3", "campaign-Campaign01", 3)]
        [TestCase("campaign-x.world-backup16", "campaign-x.world", 16)]
        [TestCase("a-backup-backup2", "a-backup", 2)]
        public void AGenerationSlotIsToldApartFromItsBody(string slot, string body, int generation)
        {
            Assert.That(BackupSaveStorage.TryParseGenerationSlot(slot, out var parsedBody, out var parsedGeneration), Is.True);
            Assert.That(parsedBody, Is.EqualTo(body));
            Assert.That(parsedGeneration, Is.EqualTo(generation));
            Assert.That(BackupSaveStorage.GenerationSlot(parsedBody, parsedGeneration), Is.EqualTo(slot));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("profile")]
        [TestCase("profile-backup")]
        [TestCase("profile-backup0")]
        [TestCase("profile-backup01")]
        [TestCase("profile-backup17")]
        [TestCase("profile-backup1a")]
        [TestCase("-backup1")]
        [TestCase(" -backup1")]
        [TestCase("campaign-Campaign01")]
        public void OtherSlotsAreNotGenerations(string slot)
        {
            Assert.That(BackupSaveStorage.TryParseGenerationSlot(slot, out var body, out var generation), Is.False);
            Assert.That(body, Is.Null);
            Assert.That(generation, Is.Zero);
        }

        [Test]
        public void WritesRotateThroughTheDefaultNumberOfGenerations()
        {
            var storage = Create(BackupSaveSpec.Default);

            for (var i = 1; i <= 5; i++)
            {
                storage.Write(_slot, "ok:" + i);
            }

            Assert.That(BackupSaveSpec.DefaultGenerations, Is.EqualTo(3));
            Assert.That(_inner.Slots[_slot], Is.EqualTo("ok:5"));
            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:4"));
            Assert.That(_inner.Slots["profile-backup2"], Is.EqualTo("ok:3"));
            Assert.That(_inner.Slots["profile-backup3"], Is.EqualTo("ok:2"));
            Assert.That(_inner.Slots.Keys, Is.EquivalentTo(new[] { _slot, "profile-backup1", "profile-backup2", "profile-backup3" }));
        }

        [Test]
        public void TheFirstWriteMakesNoGeneration()
        {
            var storage = Create(BackupSaveSpec.Default);

            storage.Write(_slot, "ok:1");

            Assert.That(_inner.Slots.Keys, Is.EquivalentTo(new[] { _slot }));
        }

        [Test]
        public void WritingTheSameContentKeepsTheGenerations()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");

            storage.Write(_slot, "ok:2");
            storage.Write(_slot, "ok:2");

            Assert.That(_inner.Slots[_slot], Is.EqualTo("ok:2"));
            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:1"));
            Assert.That(_inner.Slots.ContainsKey("profile-backup2"), Is.False);
        }

        [Test]
        public void ABrokenSlotIsNotRotatedIntoTheGenerations()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");
            _inner.Slots[_slot] = _broken;

            storage.Write(_slot, "ok:3");

            Assert.That(_inner.Slots[_slot], Is.EqualTo("ok:3"));
            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:1"));
            Assert.That(_inner.Slots.ContainsKey("profile-backup2"), Is.False);
        }

        [Test]
        public void AValidSlotIsReadWithoutALog()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");

            Assert.That(storage.TryRead(_slot, out var text), Is.True);
            Assert.That(text, Is.EqualTo("ok:2"));
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void ABrokenSlotReturnsThePreviousGeneration()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");
            storage.Write(_slot, "ok:3");
            _inner.Slots[_slot] = _broken;

            Assert.That(storage.TryRead(_slot, out var text), Is.True);
            Assert.That(text, Is.EqualTo("ok:2"));
            Assert.That(_logs, Is.EqualTo(new[] { BackupSaveLog.Restored(_slot, 1, "profile-backup1") }));
            Assert.That(_logs[0], Does.StartWith("[Save] "));
        }

        [Test]
        public void ReadingDoesNotOverwriteTheBrokenSlot()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");
            _inner.Slots[_slot] = _broken;

            storage.TryRead(_slot, out _);

            Assert.That(_inner.Slots[_slot], Is.EqualTo(_broken));
            // 1 回目は本体だけ、2 回目は世代 1 と本体を書く。
            Assert.That(_inner.Writes, Is.EqualTo(3));
        }

        [Test]
        public void BrokenGenerationsAreSkippedFromTheNewest()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");
            storage.Write(_slot, "ok:3");
            storage.Write(_slot, "ok:4");
            _inner.Slots[_slot] = _broken;
            _inner.Slots["profile-backup1"] = _broken;

            Assert.That(storage.TryRead(_slot, out var text), Is.True);
            Assert.That(text, Is.EqualTo("ok:2"));
            Assert.That(_logs, Is.EqualTo(new[] { BackupSaveLog.Restored(_slot, 2, "profile-backup2") }));
        }

        [Test]
        public void AMissingSlotIsRestoredFromAGeneration()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            storage.Write(_slot, "ok:2");
            _inner.Slots.Remove(_slot);

            Assert.That(storage.TryRead(_slot, out var text), Is.True);
            Assert.That(text, Is.EqualTo("ok:1"));
            Assert.That(_logs, Is.EqualTo(new[] { BackupSaveLog.Restored(_slot, 1, "profile-backup1") }));
        }

        [Test]
        public void WhenEveryGenerationIsBrokenNothingIsRead()
        {
            var storage = Create(BackupSaveSpec.Default);
            for (var i = 1; i <= 4; i++)
            {
                storage.Write(_slot, "ok:" + i);
            }

            foreach (var key in _inner.Slots.Keys.ToList())
            {
                _inner.Slots[key] = _broken;
            }

            Assert.That(storage.TryRead(_slot, out var text), Is.False);
            Assert.That(text, Is.Null);
            Assert.That(_logs, Is.EqualTo(new[] { BackupSaveLog.NothingRestorable(_slot, 3) }));
            Assert.That(_logs[0], Does.StartWith("[Save] "));
        }

        [Test]
        public void ASlotNeverSavedIsReadAsNoSaveWithoutALog()
        {
            var storage = Create(BackupSaveSpec.Default);

            Assert.That(storage.TryRead(_slot, out var text), Is.False);
            Assert.That(text, Is.Null);
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void GenerationsBeyondTheConfiguredCountAreNotRead()
        {
            var storage = Create(new BackupSaveSpec(1));
            _inner.Slots[_slot] = _broken;
            _inner.Slots["profile-backup1"] = _broken;
            _inner.Slots["profile-backup2"] = "ok:old";

            Assert.That(storage.TryRead(_slot, out _), Is.False);
            Assert.That(_logs, Is.EqualTo(new[] { BackupSaveLog.NothingRestorable(_slot, 1) }));
        }

        [Test]
        public void DeletingRemovesTheSlotAndEveryGeneration()
        {
            var storage = Create(BackupSaveSpec.Default);
            for (var i = 1; i <= 5; i++)
            {
                storage.Write(_slot, "ok:" + i);
            }

            _inner.Slots["other"] = "ok:other";

            storage.Delete(_slot);

            Assert.That(_inner.Slots.Keys, Is.EquivalentTo(_onlyOther));
            Assert.That(storage.TryRead(_slot, out _), Is.False);
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void DeletingAlsoRemovesGenerationsLeftByALargerCount()
        {
            var larger = Create(new BackupSaveSpec(5));
            for (var i = 1; i <= 6; i++)
            {
                larger.Write(_slot, "ok:" + i);
            }

            Create(new BackupSaveSpec(2)).Delete(_slot);

            Assert.That(_inner.Slots, Is.Empty);
        }

        [Test]
        public void LoweringTheCountDropsTheOlderGenerationsOnTheNextWrite()
        {
            var larger = Create(new BackupSaveSpec(4));
            for (var i = 1; i <= 5; i++)
            {
                larger.Write(_slot, "ok:" + i);
            }

            Create(new BackupSaveSpec(2)).Write(_slot, "ok:6");

            Assert.That(_inner.Slots.Keys, Is.EquivalentTo(new[] { _slot, "profile-backup1", "profile-backup2" }));
            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:5"));
            Assert.That(_inner.Slots["profile-backup2"], Is.EqualTo("ok:4"));
        }

        [Test]
        public void AMissingGenerationIsClosedUpOnRotation()
        {
            var storage = Create(BackupSaveSpec.Default);
            _inner.Slots[_slot] = "ok:2";
            _inner.Slots["profile-backup2"] = "ok:older";

            storage.Write(_slot, "ok:3");

            Assert.That(_inner.Slots.Keys, Is.EquivalentTo(new[] { _slot, "profile-backup1", "profile-backup2" }));
            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:2"));
            Assert.That(_inner.Slots["profile-backup2"], Is.EqualTo("ok:older"));
        }

        [Test]
        public void AnUnreadableGenerationDoesNotDropTheReadableOnesBeyondIt()
        {
            var storage = Create(BackupSaveSpec.Default);
            _inner.Slots[_slot] = "ok:4";
            _inner.Slots["profile-backup1"] = "ok:3";
            _inner.Slots["profile-backup2"] = "ok:2";
            _inner.Slots["profile-backup3"] = "ok:1";
            _inner.UnreadableSlot = "profile-backup1";

            storage.Write(_slot, "ok:5");
            _inner.UnreadableSlot = null;

            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:4"));
            Assert.That(_inner.Slots["profile-backup2"], Is.EqualTo("ok:2"));
            Assert.That(_inner.Slots["profile-backup3"], Is.EqualTo("ok:1"));
        }

        [Test]
        public void ABrokenGenerationDoesNotTakeThePlaceOfAValidOne()
        {
            var storage = Create(BackupSaveSpec.Default);
            _inner.Slots[_slot] = "ok:4";
            _inner.Slots["profile-backup1"] = "broken";
            _inner.Slots["profile-backup2"] = "ok:2";
            _inner.Slots["profile-backup3"] = "ok:1";

            storage.Write(_slot, "ok:5");

            Assert.That(_inner.Slots[_slot], Is.EqualTo("ok:5"));
            Assert.That(_inner.Slots["profile-backup1"], Is.EqualTo("ok:4"));
            Assert.That(_inner.Slots["profile-backup2"], Is.EqualTo("ok:2"));
            Assert.That(_inner.Slots["profile-backup3"], Is.EqualTo("ok:1"));
        }

        [Test]
        public void AFailedWriteKeepsTheSlotReadable()
        {
            var storage = Create(BackupSaveSpec.Default);
            storage.Write(_slot, "ok:1");
            _inner.FailWritesTo = _slot;

            Assert.Throws<InvalidOperationException>(() => storage.Write(_slot, "ok:2"));

            Assert.That(storage.TryRead(_slot, out var text), Is.True);
            Assert.That(text, Is.EqualTo("ok:1"));
        }

        [Test]
        public void AFailedWriteWhileClosingGapsKeepsEveryValidGeneration()
        {
            var storage = Create(new BackupSaveSpec(4));
            _inner.Slots[_slot] = "ok:9";
            _inner.Slots["profile-backup1"] = "bad";
            _inner.Slots["profile-backup2"] = "bad";
            _inner.Slots["profile-backup3"] = "ok:A";
            _inner.Slots["profile-backup4"] = "ok:B";
            _inner.FailWritesTo = "profile-backup3";

            Assert.Throws<InvalidOperationException>(() => storage.Write(_slot, "ok:10"));

            Assert.That(_inner.Slots["profile-backup2"], Is.EqualTo("ok:A"));
            Assert.That(_inner.Slots["profile-backup4"], Is.EqualTo("ok:B"));
            Assert.That(_inner.Slots[_slot], Is.EqualTo("ok:9"));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var storage = Create(BackupSaveSpec.Default);

            Assert.Throws<ArgumentNullException>(() => new BackupSaveStorage(null, BackupSaveSpec.Default, IsValid, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new BackupSaveStorage(_inner, null, IsValid, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new BackupSaveStorage(_inner, BackupSaveSpec.Default, null, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new BackupSaveStorage(_inner, BackupSaveSpec.Default, IsValid, null));
            Assert.Throws<ArgumentNullException>(() => storage.Write(_slot, null));
            Assert.Throws<ArgumentNullException>(() => storage.Write(null, "ok:1"));
            Assert.Throws<ArgumentException>(() => storage.TryRead("", out _));
            Assert.Throws<ArgumentException>(() => storage.Delete(" "));
            Assert.That(_inner.Slots, Is.Empty);
        }

        private BackupSaveStorage Create(BackupSaveSpec spec)
        {
            return new BackupSaveStorage(_inner, spec, IsValid, _logs.Add);
        }

        private static bool IsValid(string text)
        {
            return text.StartsWith("ok:", StringComparison.Ordinal);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public int Writes { get; private set; }

            public string FailWritesTo { get; set; }

            public string UnreadableSlot { get; set; }

            public bool TryRead(string slot, out string text)
            {
                if (string.Equals(slot, UnreadableSlot, StringComparison.Ordinal))
                {
                    text = null;
                    return false;
                }

                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                if (string.Equals(slot, FailWritesTo, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("write failed");
                }

                Writes++;
                Slots[slot] = text;
            }

            public void Delete(string slot) => Slots.Remove(slot);
        }
    }
}

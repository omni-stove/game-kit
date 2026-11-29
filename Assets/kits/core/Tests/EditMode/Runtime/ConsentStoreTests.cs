using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class ConsentStoreTests
    {
        private const long _now = 1700000000;
        private static readonly string[] _allIds = { "eula", "privacy", "telemetry" };
        private static readonly string[] _requiredIds = { "eula", "privacy" };
        private static readonly string[] _eulaAndTelemetry = { "eula", "telemetry" };

        private static readonly ConsentSpec _spec = new ConsentSpec(new[]
        {
            new ConsentDocument("eula", 2, "consent.eula.title", "consent.eula.body"),
            new ConsentDocument("privacy", 1, "consent.privacy.title", "consent.privacy.body"),
            new ConsentDocument("telemetry", 1, "consent.telemetry.title", "consent.telemetry.body", false),
        });

        private MemoryStorage _storage;
        private List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemoryStorage();
            _warnings = new List<string>();
        }

        [Test]
        public void WithNoSaveEveryDocumentIsPending()
        {
            var store = Create(_spec);

            Assert.That(store.Pending.Select(d => d.Id), Is.EqualTo(_allIds));
            Assert.That(store.NeedsAnswer, Is.True);
            Assert.That(store.AllRequiredGranted, Is.False);
            Assert.That(store.StatusOf("eula"), Is.EqualTo(ConsentStatus.Unanswered));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void AcceptSavesTheCurrentVersionAndTheTime()
        {
            var store = Create(_spec);

            store.Accept("eula");

            Assert.That(
                _storage.Slots[ConsentStore.DefaultSlot],
                Is.EqualTo("{\"format\":1,\"answers\":[{\"id\":\"eula\",\"version\":2,\"granted\":true,\"answeredAt\":1700000000}]}"));
            Assert.That(store.IsGranted("eula"), Is.True);
            Assert.That(store.StatusOf("eula"), Is.EqualTo(ConsentStatus.Granted));
        }

        [Test]
        public void AnswersAreReadBackByTheNextStore()
        {
            var first = Create(_spec);
            first.Accept("eula");
            first.Accept("privacy");
            first.Decline("telemetry");

            var second = Create(_spec);

            Assert.That(second.IsGranted("eula"), Is.True);
            Assert.That(second.IsGranted("privacy"), Is.True);
            Assert.That(second.IsGranted("telemetry"), Is.False);
            Assert.That(second.StatusOf("telemetry"), Is.EqualTo(ConsentStatus.Declined));
            Assert.That(second.AllRequiredGranted, Is.True);
            Assert.That(second.NeedsAnswer, Is.False, "a declined optional document is not asked again");
        }

        [Test]
        public void RaisingTheVersionInTheSpecAsksForConsentAgain()
        {
            var store = Create(_spec);
            store.Accept("eula");
            store.Accept("privacy");
            store.Decline("telemetry");

            var raised = new ConsentSpec(new[]
            {
                new ConsentDocument("eula", 3, "consent.eula.title", "consent.eula.body"),
                _spec.Find("privacy"),
                new ConsentDocument("telemetry", 2, "consent.telemetry.title", "consent.telemetry.body", false),
            });
            var reloaded = Create(raised);

            Assert.That(reloaded.StatusOf("eula"), Is.EqualTo(ConsentStatus.Outdated));
            Assert.That(reloaded.IsGranted("eula"), Is.False);
            Assert.That(reloaded.AllRequiredGranted, Is.False);
            Assert.That(reloaded.Pending.Select(d => d.Id), Is.EqualTo(_eulaAndTelemetry));

            reloaded.Accept("eula");

            Assert.That(reloaded.Record.Find("eula").Version, Is.EqualTo(3));
            Assert.That(reloaded.AllRequiredGranted, Is.True);
        }

        [Test]
        public void RevokeTurnsAGrantIntoADeclineOfTheCurrentVersion()
        {
            var store = Create(_spec);
            store.Accept("telemetry");

            var revoked = store.Revoke("telemetry");

            Assert.That(revoked, Is.True);
            Assert.That(store.IsGranted("telemetry"), Is.False);
            Assert.That(store.StatusOf("telemetry"), Is.EqualTo(ConsentStatus.Declined));
            Assert.That(store.Pending.Select(d => d.Id), Is.EqualTo(_requiredIds), "revoking an optional document does not ask it again");
            Assert.That(Create(_spec).IsGranted("telemetry"), Is.False, "the revoke is saved");
        }

        [Test]
        public void RevokingARequiredDocumentAsksItAgain()
        {
            var store = Create(_spec);
            store.Accept("eula");
            store.Accept("privacy");

            Assert.That(store.Revoke("eula"), Is.True);

            Assert.That(store.AllRequiredGranted, Is.False);
            Assert.That(store.Pending.Select(d => d.Id), Is.EqualTo(_eulaAndTelemetry));
        }

        [Test]
        public void RevokingWhatWasNotGrantedChangesNothing()
        {
            var store = Create(_spec);
            var changes = 0;
            store.Changed += _ => changes++;

            Assert.That(store.Revoke("telemetry"), Is.False);

            Assert.That(store.StatusOf("telemetry"), Is.EqualTo(ConsentStatus.Unanswered));
            Assert.That(_storage.Slots.ContainsKey(ConsentStore.DefaultSlot), Is.False);
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void ClearDeletesTheSlotAndAsksEverythingAgain()
        {
            var store = Create(_spec);
            store.Accept("eula");

            store.Clear();

            Assert.That(_storage.Slots.ContainsKey(ConsentStore.DefaultSlot), Is.False);
            Assert.That(store.Pending.Select(d => d.Id), Is.EqualTo(_allIds));
        }

        [Test]
        public void ChangedRingsOnEveryAnswer()
        {
            var store = Create(_spec);
            var seen = new List<ConsentStore>();
            store.Changed += seen.Add;

            store.Accept("telemetry");
            store.Revoke("telemetry");
            store.Decline("eula");
            store.Clear();

            Assert.That(seen.Count, Is.EqualTo(4));
            Assert.That(seen, Has.All.SameAs(store));
        }

        [Test]
        public void ABrokenSaveIsWarnedAndReadAsNoAnswers()
        {
            _storage.Slots[ConsentStore.DefaultSlot] = "{\"format\":1,\"answers\":[{\"id\":\"eula\"}]}";

            var store = Create(_spec);

            Assert.That(store.IsGranted("eula"), Is.False);
            Assert.That(store.Pending.Select(d => d.Id), Is.EqualTo(_allIds));
            Assert.That(_warnings.Single(), Does.StartWith(ConsentLog.LogTag));
            Assert.That(_warnings.Single(), Does.Contain(ConsentStore.DefaultSlot));
            Assert.That(_storage.Slots[ConsentStore.DefaultSlot], Is.EqualTo("{\"format\":1,\"answers\":[{\"id\":\"eula\"}]}"), "the broken save is kept until the next answer");
        }

        [Test]
        public void AFailedWriteLeavesTheAnswersAsTheyWere()
        {
            var store = Create(_spec);
            _storage.FailWrites = true;

            Assert.Throws<IOException>(() => store.Accept("eula"));

            Assert.That(store.IsGranted("eula"), Is.False);
            Assert.That(store.StatusOf("eula"), Is.EqualTo(ConsentStatus.Unanswered));
        }

        [Test]
        public void ADocumentIdNotInTheSpecIsNotGrantedAndCannotBeAnswered()
        {
            var store = Create(_spec);

            Assert.That(store.IsGranted("cloud-save"), Is.False);
            Assert.Throws<ArgumentException>(() => store.Accept("cloud-save"));
            Assert.Throws<ArgumentException>(() => store.Decline("cloud-save"));
            Assert.Throws<ArgumentException>(() => store.Revoke("cloud-save"));
            Assert.Throws<ArgumentException>(() => store.StatusOf("cloud-save"));
        }

        [Test]
        public void TheSlotCanBeChangedAndMustNotBeEmpty()
        {
            var store = new ConsentStore(_spec, _storage, "consent-test", () => _now, _warnings.Add);
            store.Accept("eula");

            Assert.That(_storage.Slots.ContainsKey("consent-test"), Is.True);
            Assert.That(ConsentStore.DefaultSlot, Is.EqualTo("consent"));
            Assert.Throws<ArgumentException>(() => new ConsentStore(_spec, _storage, " "));
            Assert.Throws<ArgumentNullException>(() => new ConsentStore(null, _storage));
            Assert.Throws<ArgumentNullException>(() => new ConsentStore(_spec, null));
        }

        [Test]
        public void TheAnswersAreKeptInAFileThroughTheRuntimeStorage()
        {
            var folder = Path.Combine(Path.GetTempPath(), "GameKitConsentTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                new ConsentStore(_spec, new FileSaveStorage(folder), clock: () => _now).Accept("eula");

                Assert.That(File.Exists(Path.Combine(folder, ConsentStore.DefaultSlot + FileSaveStorage.FileExtension)), Is.True);
                Assert.That(new ConsentStore(_spec, new FileSaveStorage(folder)).IsGranted("eula"), Is.True);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private ConsentStore Create(ConsentSpec spec)
        {
            return new ConsentStore(spec, _storage, ConsentStore.DefaultSlot, () => _now, _warnings.Add);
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

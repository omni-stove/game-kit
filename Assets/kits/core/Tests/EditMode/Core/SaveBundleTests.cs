using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveBundleTests
    {
        private const string _slot = "campaign-m1";
        private const string _scene = "m1";

        private static readonly string[] _bodyAndWorldSlots = { "campaign-m1", "campaign-m1.world" };
        private static readonly string[] _doorAndEnemy = { "m1/door-1=open", "m1/enemy-1=defeated" };
        private static readonly string[] _doorOnly = { "m1/door-1=open" };
        private static readonly string[] _infoSlots =
        {
            "campaign-m1",
            "campaign-m1-backup1",
            "campaign-m1.info",
            "campaign-m1.world",
            "campaign-m1.world-backup1",
        };

        private MemoryStorage _inner;
        private List<string> _logs;

        [SetUp]
        public void SetUp()
        {
            _inner = new MemoryStorage();
            _logs = new List<string>();
        }

        [Test]
        public void TheWorldStateAndTheInfoLiveBesideTheBody()
        {
            Assert.That(SaveBundle.WorldStateSlot(_slot), Is.EqualTo("campaign-m1.world"));
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState("campaign-m1.world", out var body), Is.True);
            Assert.That(body, Is.EqualTo(_slot));
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState("campaign-m1", out _), Is.False);
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState("campaign-m1.world-backup1", out _), Is.False);
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState(".world", out _), Is.False);
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState("a.b.world", out _), Is.False);
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState(null, out _), Is.False);
            Assert.Throws<ArgumentException>(() => SaveBundle.WorldStateSlot("a.b"));
            Assert.Throws<ArgumentNullException>(() => SaveBundle.WorldStateSlot(null));
        }

        [Test]
        public void ThePairStampIsFnv1aOfTheBody()
        {
            Assert.That(SaveBundle.PairStamp(string.Empty), Is.EqualTo("cbf29ce484222325"));
            Assert.That(SaveBundle.PairStamp("a"), Is.EqualTo("af63dc4c8601ec8c"));
            Assert.That(SaveBundle.PairStamp("body-1"), Is.EqualTo(SaveBundle.PairStamp(new string("body-1".ToCharArray()))));
            Assert.That(SaveBundle.PairStamp("body-1"), Is.Not.EqualTo(SaveBundle.PairStamp("body-2")));
            Assert.Throws<ArgumentNullException>(() => SaveBundle.PairStamp(null));
        }

        [Test]
        public void WritingThenReadingGivesTheBodyAndItsWorldState()
        {
            var bundle = Create();
            var world = Ledger(("door-1", "open"), ("enemy-1", "defeated"));

            bundle.Write(_slot, "body-1", world);

            Assert.That(_inner.Slots.Keys.OrderBy(k => k, StringComparer.Ordinal), Is.EqualTo(_bodyAndWorldSlots));
            Assert.That(_inner.Slots["campaign-m1"], Is.EqualTo("body-1"));
            Assert.That(
                _inner.Slots["campaign-m1.world"],
                Is.EqualTo(
                    "{\"version\":1,\"entries\":["
                    + "{\"scene\":\"#save\",\"id\":\"body\",\"state\":\"" + SaveBundle.PairStamp("body-1") + "\"},"
                    + "{\"scene\":\"m1\",\"id\":\"door-1\",\"state\":\"open\"},"
                    + "{\"scene\":\"m1\",\"id\":\"enemy-1\",\"state\":\"defeated\"}]}"));
            Assert.That(world.Count, Is.EqualTo(2), "the ledger the objects hold gets no pair entry");

            Assert.That(bundle.TryRead(_slot, out var body, out var read), Is.True);
            Assert.That(body, Is.EqualTo("body-1"));
            Assert.That(read.Entries.Select(e => e.ToString()), Is.EqualTo(_doorAndEnemy));
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void NoSaveReadsAsNothingWithAnEmptyWorldState()
        {
            var bundle = Create();

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.False);
            Assert.That(body, Is.Null);
            Assert.That(world.Count, Is.Zero);
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void ASaveWrittenBeforeWorldStatesStartsWithObjectsAsPlaced()
        {
            _inner.Slots[_slot] = "body-old";
            var bundle = Create();

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.True);
            Assert.That(body, Is.EqualTo("body-old"));
            Assert.That(world.Count, Is.Zero);
            Assert.That(_logs, Is.Empty, "having no world state is normal for an old save");
        }

        [Test]
        public void ABrokenBodyComesBackWithTheWorldStateWrittenWithIt()
        {
            var bundle = Create();
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));
            bundle.Write(_slot, "body-2", Ledger(("door-1", "open"), ("pickup-1", "taken")));
            _inner.Slots[_slot] = "broken";

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.True);

            Assert.That(body, Is.EqualTo("body-1"));
            Assert.That(world.Entries.Select(e => e.ToString()), Is.EqualTo(_doorOnly));
            Assert.That(_logs, Is.EqualTo(new[]
            {
                BackupSaveLog.Restored(_slot, 1, "campaign-m1-backup1"),
                SaveBundleLog.WorldStateFromGeneration(_slot, 1, "campaign-m1.world-backup1"),
            }));
        }

        [Test]
        public void AFailedBodyWriteKeepsThePreviousPairReadable()
        {
            var bundle = Create();
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));
            _inner.FailWritesTo = _slot;

            Assert.Throws<InvalidOperationException>(() => bundle.Write(_slot, "body-2", Ledger(("door-1", "open"), ("pickup-1", "taken"))));
            _inner.FailWritesTo = null;

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.True);
            Assert.That(body, Is.EqualTo("body-1"));
            Assert.That(world.Entries.Select(e => e.ToString()), Is.EqualTo(_doorOnly));
            Assert.That(_logs, Is.EqualTo(new[] { SaveBundleLog.WorldStateFromGeneration(_slot, 1, "campaign-m1.world-backup1") }));
        }

        [Test]
        public void ChangingOnlyTheWorldStateKeepsThePreviousPairInTheGenerations()
        {
            var bundle = Create();
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));
            bundle.Write(_slot, "body-2", Ledger(("door-1", "open")));
            for (var i = 0; i < 4; i++)
            {
                bundle.Write(_slot, "body-2", Ledger(("door-1", "open"), ("pickup-" + i, "taken")));
            }

            _inner.Slots[_slot] = "broken";

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.True);
            Assert.That(body, Is.EqualTo("body-1"));
            Assert.That(world.Entries.Select(e => e.ToString()), Is.EqualTo(_doorOnly));
        }

        [Test]
        public void WritingOverABrokenBodyKeepsTheWorldStateGenerationsBesideTheBodyOnes()
        {
            var bundle = Create();
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));
            bundle.Write(_slot, "body-2", Ledger(("door-2", "open")));
            bundle.Write(_slot, "body-3", Ledger(("door-3", "open")));
            _inner.Slots[_slot] = "broken";

            bundle.Write(_slot, "body-4", Ledger(("door-4", "open")));

            Assert.That(_inner.Slots["campaign-m1-backup1"], Is.EqualTo("body-2"));
            Assert.That(_inner.Slots["campaign-m1-backup2"], Is.EqualTo("body-1"));
            Assert.That(_inner.Slots["campaign-m1.world-backup1"], Does.Contain(SaveBundle.PairStamp("body-2")));
            Assert.That(_inner.Slots["campaign-m1.world-backup2"], Does.Contain(SaveBundle.PairStamp("body-1")));

            _inner.Slots[_slot] = "broken";
            _inner.Slots.Remove("campaign-m1-backup1");

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.True);
            Assert.That(body, Is.EqualTo("body-1"));
            Assert.That(world.Entries.Select(e => e.ToString()), Is.EqualTo(_doorOnly));
        }

        [Test]
        public void AWorldStateOfAnotherBodyIsNotRestored()
        {
            var bundle = Create();
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));

            // クラウドから本体だけが新しく届いたときと同じ形。
            _inner.Slots[_slot] = "body-from-elsewhere";

            Assert.That(bundle.TryRead(_slot, out var body, out var world), Is.True);
            Assert.That(body, Is.EqualTo("body-from-elsewhere"));
            Assert.That(world.Count, Is.Zero);
            Assert.That(_logs, Is.EqualTo(new[] { SaveBundleLog.NoMatchingWorldState(_slot, BackupSaveSpec.DefaultGenerations) }));
        }

        [Test]
        public void ABrokenWorldStateIsSkipped()
        {
            var bundle = Create();
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));
            _inner.Slots["campaign-m1.world"] = "{ broken";

            Assert.That(bundle.TryRead(_slot, out _, out var world), Is.True);
            Assert.That(world.Count, Is.Zero);
            Assert.That(_logs, Is.EqualTo(new[] { SaveBundleLog.NoMatchingWorldState(_slot, BackupSaveSpec.DefaultGenerations) }));
        }

        [Test]
        public void TheInfoIsWrittenReadAndDeletedWithTheRest()
        {
            var bundle = Create();
            var info = new SaveSlotInfo(new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc), 125, "campaign.mission.m1.name");
            bundle.Write(_slot, "body-1", Ledger(("door-1", "open")));
            bundle.Write(_slot, "body-2", Ledger(("door-1", "open")));
            bundle.WriteInfo(_slot, info);

            var read = bundle.ReadInfo(_slot);
            Assert.That(read.Status, Is.EqualTo(SaveSlotInfoReadStatus.Read));
            Assert.That(read.Info.PlayTimeSeconds, Is.EqualTo(125));
            Assert.That(read.Info.LocationKey, Is.EqualTo("campaign.mission.m1.name"));
            Assert.That(_inner.Slots.Keys.OrderBy(k => k, StringComparer.Ordinal), Is.EqualTo(_infoSlots));

            bundle.Delete(_slot);

            Assert.That(_inner.Slots, Is.Empty);
            Assert.That(bundle.ReadInfo(_slot).Status, Is.EqualTo(SaveSlotInfoReadStatus.Missing));
        }

        [Test]
        public void TheBodyMustBeAPlainSlotName()
        {
            var bundle = Create();

            Assert.Throws<ArgumentException>(() => bundle.Write("a.b", "body-1", new WorldStateLedger()));
            Assert.Throws<ArgumentException>(() => bundle.TryRead("a/b", out _, out _));
            Assert.Throws<ArgumentNullException>(() => bundle.Write(_slot, null, new WorldStateLedger()));
            Assert.Throws<ArgumentNullException>(() => bundle.Write(_slot, "body-1", null));
            Assert.Throws<ArgumentNullException>(() => new SaveBundle(null, BackupSaveSpec.Default, IsBody, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new SaveBundle(_inner, null, IsBody, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new SaveBundle(_inner, BackupSaveSpec.Default, null, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new SaveBundle(_inner, BackupSaveSpec.Default, IsBody, null));
        }

        [Test]
        public void ABodyNamedLikeABackupGenerationIsRefusedAndLeavesTheOtherSaveAlone()
        {
            var bundle = Create();
            bundle.Write("save", "body-1", new WorldStateLedger());
            bundle.Write("save", "body-2", new WorldStateLedger());
            var before = new Dictionary<string, string>(_inner.Slots);

            Assert.That(_inner.Slots["save-backup1"], Is.EqualTo("body-1"));
            Assert.Throws<ArgumentException>(() => bundle.Write("save-backup1", "body-3", new WorldStateLedger()));
            Assert.Throws<ArgumentException>(() => bundle.TryRead("save-backup1", out _, out _));
            Assert.Throws<ArgumentException>(() => bundle.Delete("save-backup1"));
            Assert.Throws<ArgumentException>(() => SaveBundle.WorldStateSlot("save-backup1"));
            Assert.That(SaveBundle.TryGetBodySlotOfWorldState("save-backup1.world", out _), Is.False);
            Assert.That(_inner.Slots, Is.EqualTo(before));
        }

        [Test]
        public void OnlyALedgerCountsAsAReadableWorldState()
        {
            Assert.That(SaveBundle.IsReadableWorldState("{\"version\":1,\"entries\":[]}"), Is.True);
            Assert.That(SaveBundle.IsReadableWorldState("{\"version\":2,\"entries\":[]}"), Is.False);
            Assert.That(SaveBundle.IsReadableWorldState("{ broken"), Is.False);
            Assert.That(SaveBundle.IsReadableWorldState(null), Is.False);
        }

        private SaveBundle Create()
        {
            return new SaveBundle(_inner, BackupSaveSpec.Default, IsBody, _logs.Add);
        }

        private static bool IsBody(string text)
        {
            return text.StartsWith("body-", StringComparison.Ordinal);
        }

        private static WorldStateLedger Ledger(params (string Id, string State)[] entries)
        {
            var ledger = new WorldStateLedger();
            foreach (var entry in entries)
            {
                ledger.Set(_scene, entry.Id, entry.State);
            }

            return ledger;
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public string FailWritesTo { get; set; }

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                if (string.Equals(slot, FailWritesTo, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("write failed");
                }

                Slots[slot] = text;
            }

            public void Delete(string slot)
            {
                Slots.Remove(slot);
            }
        }
    }
}

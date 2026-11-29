using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class CloudSaveSyncConsentTests
    {
        private const string Slot = "progress";

        private MemoryStorage _storage;
        private RecordingBackend _backend;
        private bool _allowed;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemoryStorage();
            _backend = new RecordingBackend { SignedInAccount = "player-1" };
            _allowed = false;
        }

        [Test]
        public void NothingReachesTheBackendUntilThePlayerConsents()
        {
            var sync = Create();
            sync.Write(Slot, "{}");

            LogAssert.Expect(LogType.Log, CloudSaveLog.WaitingForConsent(1));
            sync.Tick(0d);
            sync.Tick(1d);

            Assert.That(_backend.Ticks, Is.Zero, "not even the sign-in is checked");
            Assert.That(_backend.Calls, Is.Empty);
            Assert.That(sync.IsSignedIn, Is.False);
            Assert.That(sync.IsWaitingForConsent, Is.True);
            Assert.That(sync.PendingCount, Is.EqualTo(1), "the written slot waits to be sent");
            Assert.That(_storage.Slots.ContainsKey(Slot), Is.True, "the save is still kept locally");

            _allowed = true;
            LogAssert.Expect(LogType.Log, CloudSaveLog.ConsentGiven(1));
            sync.Tick(2d);

            Assert.That(_backend.Ticks, Is.EqualTo(1));
            Assert.That(sync.IsSignedIn, Is.True);
            Assert.That(sync.IsWaitingForConsent, Is.False);
            Assert.That(_backend.Calls, Is.EqualTo(new[] { "list" }));
        }

        [Test]
        public void WithdrawingTheConsentDropsTheAnswerInFlightAndRetriesItLater()
        {
            _allowed = true;
            var sync = Create();
            sync.Tick(0d);
            Assert.That(_backend.Calls, Is.EqualTo(new[] { "list" }));
            Assert.That(sync.IsBusy, Is.True);

            _allowed = false;
            LogAssert.Expect(LogType.Log, CloudSaveLog.WaitingForConsent(2));
            sync.Tick(1d);
            _backend.AnswerList(new[] { CloudSaveSync.FileNameOf(Slot) });

            Assert.That(sync.IsBusy, Is.False);
            Assert.That(sync.PendingCount, Is.EqualTo(2), "the list and the startup slot wait for the consent");

            _allowed = true;
            LogAssert.Expect(LogType.Log, CloudSaveLog.ConsentGiven(2));
            sync.Tick(2d);

            Assert.That(_backend.Calls, Is.EqualTo(new[] { "list", "list" }), "the dropped list is asked again");
        }

        [Test]
        public void WithoutAConsentCheckTheSyncRunsAsBefore()
        {
            var sync = new CloudSaveSync(_storage, _backend, s => s == Slot, new[] { Slot }, () => 1000L);

            sync.Tick(0d);

            Assert.That(sync.CanSync, Is.True);
            Assert.That(_backend.Calls, Is.EqualTo(new[] { "list" }));
        }

        private CloudSaveSync Create()
        {
            return new CloudSaveSync(_storage, _backend, s => s == Slot, new[] { Slot }, () => 1000L, () => _allowed);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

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

        // 呼び戻しを返さずに持っておき、答える時をテストが決める。
        private sealed class RecordingBackend : ICloudSaveBackend
        {
            private Action<IReadOnlyList<string>, string> _list;

            public string SignedInAccount { get; set; }

            public int MaxFileNameLength => 64;

            public int Ticks { get; private set; }

            public List<string> Calls { get; } = new List<string>();

            public void Tick()
            {
                Ticks++;
            }

            public void List(Action<IReadOnlyList<string>, string> done)
            {
                Calls.Add("list");
                _list = done;
            }

            public void Read(string fileName, Action<string, string> done)
            {
                Calls.Add("read " + fileName);
            }

            public void Write(string fileName, string text, Action<string> done)
            {
                Calls.Add("write " + fileName);
            }

            public void AnswerList(IReadOnlyList<string> fileNames)
            {
                var done = _list;
                _list = null;
                done?.Invoke(fileNames, null);
            }
        }
    }
}

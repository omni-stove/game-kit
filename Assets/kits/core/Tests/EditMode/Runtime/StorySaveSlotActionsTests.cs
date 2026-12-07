using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class StorySaveSlotActionsTests
    {
        private const string Tag = "[TestSave]";

        private StorySaveSlotActions _actions;
        private Storage _storage;
        private StorySaveSlots _saves;

        [SetUp]
        public void SetUp()
        {
            _actions = new StorySaveSlotActions(Tag);
            _storage = new Storage();
            _saves = new StorySaveSlots(_storage, StorySaveSlotJson.Parse("{\"slotCount\": 3}", "test"));
        }

        [Test]
        public void ASavedSlotLoadsBackWhatTheGameWrote()
        {
            Assert.That(_actions.Save(_saves, 2, null, () => ("ch1", "{\"at\": 4}")), Is.True);

            StorySaveSlot applied = null;
            Assert.That(_actions.Load(_saves, 2, slot => applied = slot), Is.True);
            Assert.That(applied.Number, Is.EqualTo(2));
            Assert.That(applied.Header.ChapterId, Is.EqualTo("ch1"));
            Assert.That(applied.Data, Is.EqualTo("{\"at\": 4}"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void WithoutStorageNothingIsSavedOrLoaded()
        {
            var wrote = false;

            LogAssert.Expect(LogType.Warning, Tag + " could not save to slot 1: no save storage is in use");
            Assert.That(_actions.Save(null, 1, null, () => { wrote = true; return ("ch1", "{}"); }), Is.False);
            LogAssert.Expect(LogType.Warning, Tag + " could not load slot 1: no save storage is in use");
            Assert.That(_actions.Load(null, 1, _ => Assert.Fail("nothing should be applied")), Is.False);
            Assert.That(wrote, Is.False);
        }

        [Test]
        public void ARefusedSaveWritesNothing()
        {
            var wrote = false;

            LogAssert.Expect(LogType.Warning, Tag + " could not save to slot 1: no game is being played");
            Assert.That(_actions.Save(_saves, 1, "no game is being played", () => { wrote = true; return ("ch1", "{}"); }), Is.False);
            Assert.That(wrote, Is.False);
            Assert.That(_saves.Load(1).HasSave, Is.False);
        }

        [Test]
        public void ADiskErrorIsLoggedInsteadOfThrown()
        {
            _storage.Failure = new IOException("disk full");

            LogAssert.Expect(LogType.Error, Tag + " could not save to slot 1: disk full");
            Assert.That(_actions.Save(_saves, 1, null, () => ("ch1", "{}")), Is.False);

            _storage.Failure = new UnauthorizedAccessException("read only");
            LogAssert.Expect(LogType.Error, Tag + " could not save to slot 1: read only");
            Assert.That(_actions.Save(_saves, 1, string.Empty, () => ("ch1", "{}")), Is.False);
        }

        [Test]
        public void AnEmptySlotAndABrokenSlotAreNotLoaded()
        {
            _storage.Write(_saves.SlotName(3), "{not json");

            LogAssert.Expect(LogType.Warning, Tag + " could not load slot 1: the slot is empty");
            Assert.That(_actions.Load(_saves, 1, _ => Assert.Fail("an empty slot is not applied")), Is.False);
            LogAssert.Expect(LogType.Warning, new Regex("^" + Regex.Escape(Tag) + " could not load slot 3: .+"));
            Assert.That(_actions.Load(_saves, 3, _ => Assert.Fail("a broken slot is not applied")), Is.False);
        }

        [Test]
        public void ASaveTheGameCannotUseIsRefused()
        {
            _actions.Save(_saves, 1, null, () => ("ch9", "{}"));

            LogAssert.Expect(LogType.Error, Tag + " could not load slot 1: no chapter 'ch9'");
            Assert.That(_actions.Load(_saves, 1, _ => throw new ArgumentException("no chapter 'ch9'")), Is.False);
            LogAssert.Expect(LogType.Error, Tag + " could not load slot 1: bad data");
            Assert.That(_actions.Load(_saves, 1, _ => throw new FormatException("bad data")), Is.False);
        }

        [Test]
        public void ANumberOutsideTheSlotsThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _actions.Save(_saves, 4, null, () => ("ch1", "{}")));
            Assert.Throws<ArgumentOutOfRangeException>(() => _actions.Load(_saves, 0, _ => { }));
        }

        [Test]
        public void TheActionsNeedATagAndWhatToDo()
        {
            Assert.Throws<ArgumentNullException>(() => new StorySaveSlotActions(null));
            Assert.Throws<ArgumentNullException>(() => _actions.Save(_saves, 1, null, null));
            Assert.Throws<ArgumentNullException>(() => _actions.Load(_saves, 1, null));
            Assert.That(_actions.LogTag, Is.EqualTo(Tag));
        }

        private sealed class Storage : ISaveStorage
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>(StringComparer.Ordinal);

            public Exception Failure { get; set; }

            public bool TryRead(string slot, out string text)
            {
                return _texts.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                if (Failure != null)
                {
                    throw Failure;
                }

                _texts[slot] = text;
            }

            public void Delete(string slot)
            {
                _texts.Remove(slot);
            }
        }
    }
}

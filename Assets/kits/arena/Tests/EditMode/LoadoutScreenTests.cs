using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Arena.Core;
using Arena.Runtime;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arena.Tests
{
    public sealed class LoadoutScreenTests
    {
        private GameObject _host;
        private LoadoutScreen _screen;

        [SetUp]
        public void SetUp()
        {
            ArenaSignals.ResetAll();
            _host = new GameObject("LoadoutScreenTest");
            _screen = _host.AddComponent<LoadoutScreen>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            ArenaSignals.ResetAll();
        }

        [Test]
        public void TheScreenShowsTheEditorAlreadyPublishedWithNamesFromTheTextTable()
        {
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));
            _screen.Use(Strings());

            _screen.Attach();

            Assert.That(_screen.IsVisible, Is.True);
            Assert.That(_screen.Rows, Has.Count.EqualTo(PartSlots.All.Count));
            Assert.That(_screen.Rows[0].Slot, Is.EqualTo(PartSlot.Frame));
            Assert.That(_screen.Rows[0].SlotText, Is.EqualTo("Frame"));
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("Sturdy frame"));
            Assert.That(_screen.Rows[0].Selected, Is.True);
            Assert.That(_screen.Rows[0].Changed, Is.False);
            Assert.That(_screen.Rows[0].ChoiceCount, Is.EqualTo(2));
            Assert.That(_screen.Rows[1].Selected, Is.False);
            Assert.That(_screen.Rows[1].ChoiceCount, Is.EqualTo(1));
        }

        [Test]
        public void WithoutATextTableTheKeysAreShown()
        {
            _screen.Attach();

            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));

            Assert.That(_screen.Rows[1].SlotText, Is.EqualTo(LoadoutScreen.DefaultSlotKeyPrefix + "legs"));
            Assert.That(_screen.Rows[1].PartText, Is.EqualTo("arena.part.legs.spring"));
        }

        [Test]
        public void ChangesGoOutThroughTheSignalAndComeBackToTheRows()
        {
            var heard = new List<LoadoutEditor>();
            ArenaSignals.Loadout.Changed += heard.Add;
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);
            ArenaSignals.Loadout.Publish(editor);
            _screen.Use(Strings());
            _screen.Attach();

            Assert.That(_screen.Cycle(1), Is.True);

            Assert.That(heard, Has.Count.EqualTo(2));
            Assert.That(heard[1], Is.SameAs(editor));
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("Nimble frame"));
            Assert.That(_screen.Rows[0].Changed, Is.True);

            _screen.MoveSlot(1);
            Assert.That(_screen.Rows[1].Selected, Is.True);
            Assert.That(_screen.Cycle(1), Is.False, "legs not owned cannot be put on");
            Assert.That(heard, Has.Count.EqualTo(3));

            _screen.Revert();
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("Sturdy frame"));
        }

        [Test]
        public void ConfirmingPublishesTheStatsAndSavesTheOwnedParts()
        {
            var storage = new MemoryStorage();
            var saves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, PartCatalog.Default, _ => { });
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));
            _screen.Use(null, saves);
            _screen.Attach();
            _screen.Cycle(1);

            Assert.That(_screen.Confirm(), Is.True);

            Assert.That(ArenaSignals.LocalRobot.Value, Is.SameAs(_screen.Editor.Stats));
            Assert.That(_screen.Rows[0].Changed, Is.False);
            Assert.That(OwnedPartsJson.TryLoad(saves, PartCatalog.Default, out var loaded), Is.True);
            Assert.That(loaded.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(loaded.PartIds, Is.EqualTo(OwnedParts.Starter.PartIds));
        }

        [Test]
        public void ALoadoutThatCannotBeBuiltIsNotConfirmed()
        {
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default, new BodyStats(maxHealth: 100)));
            _screen.Attach();
            _screen.Cycle(1);

            Assert.That(_screen.Confirm(), Is.False);
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.False);
        }

        [Test]
        public void AFailedSaveIsLoggedAndTheLoadoutIsStillConfirmed()
        {
            var saves = new SaveBundle(new FailingStorage(), BackupSaveSpec.Default, _ => true, _ => { });
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));
            _screen.Use(null, saves);
            _screen.Attach();
            _screen.Cycle(1);
            LogAssert.Expect(LogType.Error, Log.SaveFailed(OwnedPartsJson.DefaultSlot, "disk full"));
            LogAssert.Expect(LogType.Exception, new Regex("IOException: disk full"));

            Assert.That(_screen.Confirm(), Is.True);

            Assert.That(_screen.Editor.Owned.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.True);
        }

        [Test]
        public void ClearingTheSignalHidesTheScreenAndDetachingStopsListening()
        {
            _screen.Attach();
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));

            ArenaSignals.Loadout.Clear();
            Assert.That(_screen.IsVisible, Is.False);
            Assert.That(_screen.Rows, Is.Empty);

            _screen.Detach();
            ArenaSignals.Loadout.Publish(new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default));
            Assert.That(_screen.IsVisible, Is.False);
            Assert.That(_screen.Confirm(), Is.False);
        }

        [Test]
        public void TheSaveSlotIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => _screen.Use(null, null, null));
        }

        private static StringTable Strings()
        {
            return new StringTable(new[]
            {
                new KeyValuePair<string, string>("arena.slot.frame", "Frame"),
                new KeyValuePair<string, string>("arena.slot.legs", "Legs"),
                new KeyValuePair<string, string>("arena.part.frame.sturdy", "Sturdy frame"),
                new KeyValuePair<string, string>("arena.part.frame.nimble", "Nimble frame"),
            });
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return _files.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                _files[slot] = text;
            }

            public void Delete(string slot)
            {
                _files.Remove(slot);
            }
        }

        private sealed class FailingStorage : ISaveStorage
        {
            public bool TryRead(string slot, out string text)
            {
                text = null;
                return false;
            }

            public void Write(string slot, string text)
            {
                throw new IOException("disk full");
            }

            public void Delete(string slot)
            {
            }
        }
    }
}

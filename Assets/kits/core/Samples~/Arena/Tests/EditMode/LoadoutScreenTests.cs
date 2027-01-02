using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Samples.Arena.Tests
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
        public void TheScreenShowsTheCareerAlreadyPublishedWithNamesFromTheTextTable()
        {
            ArenaSignals.Loadout.Publish(NewCareer());
            _screen.Use(Strings());

            _screen.Attach();

            Assert.That(_screen.IsVisible, Is.True);
            Assert.That(_screen.Rows, Has.Count.EqualTo(Armory.Default.Slots.Count));
            Assert.That(_screen.Rows[0].SlotId, Is.EqualTo(Armory.FrameSlotId));
            Assert.That(_screen.Rows[0].SlotText, Is.EqualTo("Frame"));
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("Sturdy frame"));
            Assert.That(_screen.Rows[0].Selected, Is.True);
            Assert.That(_screen.Rows[0].Changed, Is.False);
            Assert.That(_screen.Rows[0].ChoiceCount, Is.EqualTo(2));
            Assert.That(_screen.Rows[1].Selected, Is.False);
            Assert.That(_screen.Rows[1].ChoiceCount, Is.EqualTo(1));
            Assert.That(_screen.SelectedSlotId, Is.EqualTo(Armory.FrameSlotId));
        }

        [Test]
        public void WithoutATextTableTheKeysAreShown()
        {
            _screen.Attach();

            ArenaSignals.Loadout.Publish(NewCareer());

            Assert.That(_screen.Rows[1].SlotText, Is.EqualTo(LoadoutScreen.DefaultSlotKeyPrefix + "legs"));
            Assert.That(_screen.Rows[1].PartText, Is.EqualTo("arena.part.legs.spring"));
        }

        [Test]
        public void TheRowsFollowTheSlotsOfThePartsTable()
        {
            const string chipId = "3c9a8e51-2b7d-4f06-a1e4-7d5b0c2f9a61";
            var armory = new Armory(
                new[] { new ItemSpec(chipId, "arena.part.chip") },
                new EquipmentSpec(Armory.DefaultSourcePrefix, new[] { new EquipmentSlotSpec("chip"), new EquipmentSlotSpec(Armory.GunSlotId) }, new[] { new EquipmentItemSpec(chipId, new[] { "chip" }) }),
                new[] { Armory.GunSlotId });
            var robot = new RobotSpec("robot.only", "arena.robot.only", new[] { new EquippedItem("chip", chipId) });
            var content = new Content(Spec.Default, armory, new RobotCatalog(new[] { robot }), StageSpec.Defaults, new[] { new BehaviorTreeSpec(LockOnBrain.BrawlerId, BehaviorNodeSpec.Action(LockOnBrain.Hold)) });
            var career = new Career(content, Career.FallbackTournament(content), Career.FallbackOwned(content));
            _screen.SlotKeyPrefix = "game.slot.";
            _screen.Attach();

            ArenaSignals.Loadout.Publish(career);

            Assert.That(_screen.Rows, Has.Count.EqualTo(2));
            Assert.That(_screen.Rows[0].SlotText, Is.EqualTo("game.slot.chip"), "a slot without a nameKey is named by the prefix and its id");
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("arena.part.chip"));
            Assert.That(_screen.Rows[1].SlotId, Is.EqualTo(Armory.GunSlotId));
            Assert.That(_screen.Rows[1].PartText, Is.Empty, "an empty slot");
            Assert.That(_screen.Rows[1].ChoiceCount, Is.Zero);
        }

        [Test]
        public void ChoosingChangesOnlyTheDraftUntilItIsConfirmed()
        {
            var heard = new List<Career>();
            ArenaSignals.Loadout.Changed += heard.Add;
            var career = NewCareer();
            ArenaSignals.Loadout.Publish(career);
            _screen.Use(Strings());
            _screen.Attach();

            Assert.That(_screen.Cycle(1), Is.True);

            Assert.That(heard, Has.Count.EqualTo(1), "a choice does not go out through the signal");
            Assert.That(_screen.Draft.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId), "the career keeps its parts until the choice is confirmed");
            Assert.That(_screen.HasChanges, Is.True);
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("Nimble frame"));
            Assert.That(_screen.Rows[0].Changed, Is.True);

            _screen.MoveSlot(1);
            Assert.That(_screen.Rows[1].Selected, Is.True);
            Assert.That(_screen.SelectedSlotId, Is.EqualTo(Armory.LegsSlotId));
            Assert.That(_screen.Cycle(1), Is.False, "legs not owned cannot be put on");

            _screen.MoveSlot(-2);
            Assert.That(_screen.SelectedSlotId, Is.EqualTo(Armory.PodSlotId), "past the first slot it comes round to the last");

            _screen.Revert();
            Assert.That(_screen.Rows[0].PartText, Is.EqualTo("Sturdy frame"));
            Assert.That(_screen.HasChanges, Is.False);
        }

        [Test]
        public void PublishingTheSameCareerAgainKeepsTheDraft()
        {
            var career = NewCareer();
            ArenaSignals.Loadout.Publish(career);
            _screen.Attach();
            _screen.Cycle(1);

            ArenaSignals.Loadout.Publish(career);

            Assert.That(_screen.HasChanges, Is.True);
            ArenaSignals.Loadout.Publish(NewCareer());
            Assert.That(_screen.HasChanges, Is.False, "another career starts from its own parts");
        }

        [Test]
        public void ConfirmingEquipsTheCareerPublishesTheBuildAndSavesTheHoldings()
        {
            var storage = new MemoryStorage();
            var saves = HoldingsJson.OpenSaves(storage, BackupSaveSpec.Default, Armory.Default, _ => { });
            var career = NewCareer();
            ArenaSignals.Loadout.Publish(career);
            _screen.Use(null, saves);
            _screen.Attach();
            _screen.Cycle(1);

            Assert.That(_screen.Confirm(), Is.True);

            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(career.Stats.Value(ArenaStats.MaxHealth), Is.EqualTo(500f));
            Assert.That(ArenaSignals.LocalRobot.Value.MaxHealth, Is.EqualTo(500));
            Assert.That(ArenaSignals.LocalRobot.Value.Equipped, Is.EqualTo(career.Equipment.Equipped));
            Assert.That(_screen.Rows[0].Changed, Is.False);
            Assert.That(HoldingsJson.TryLoad(saves, Armory.Default, out var loaded), Is.True);
            Assert.That(loaded.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(loaded.Carried, Is.EqualTo(new[] { Armory.SturdyFrameId }));
        }

        [Test]
        public void ACareerInARoundIsNotConfirmed()
        {
            var career = NewCareer();
            career.StartRound(RobotCatalog.BastionId);
            ArenaSignals.Loadout.Publish(career);
            _screen.Attach();
            _screen.Cycle(1);

            Assert.That(_screen.CanConfirm, Is.False);
            Assert.That(_screen.Confirm(), Is.False);
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.False);
            Assert.That(career.Equipment.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId));
        }

        [Test]
        public void AFailedSaveIsLoggedAndTheChoiceIsStillConfirmed()
        {
            var saves = new SaveBundle(new FailingStorage(), BackupSaveSpec.Default, _ => true, _ => { });
            var career = NewCareer();
            ArenaSignals.Loadout.Publish(career);
            _screen.Use(null, saves);
            _screen.Attach();
            _screen.Cycle(1);
            LogAssert.Expect(LogType.Error, Log.SaveFailed(HoldingsJson.DefaultSlot, "disk full"));
            LogAssert.Expect(LogType.Exception, new Regex("IOException: disk full"));

            Assert.That(_screen.Confirm(), Is.True);

            Assert.That(career.Owned.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.True);
        }

        [Test]
        public void ClearingTheSignalHidesTheScreenAndDetachingStopsListening()
        {
            _screen.Attach();
            ArenaSignals.Loadout.Publish(NewCareer());

            ArenaSignals.Loadout.Clear();
            Assert.That(_screen.IsVisible, Is.False);
            Assert.That(_screen.Rows, Is.Empty);
            Assert.That(_screen.Draft, Is.Null);
            Assert.That(_screen.SelectedSlotId, Is.Null);

            _screen.Detach();
            ArenaSignals.Loadout.Publish(NewCareer());
            Assert.That(_screen.IsVisible, Is.False);
            Assert.That(_screen.Confirm(), Is.False);
            Assert.That(_screen.Cycle(1), Is.False);
        }

        [Test]
        public void TheSaveSlotIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => _screen.Use(null, null, null));
        }

        [Test]
        public void KeysAreIgnoredWhileThePauseIsOpen()
        {
            var before = TimeScaleArbiter.Pause;
            try
            {
                ArenaSignals.Loadout.Publish(NewCareer());
                _screen.Attach();
                _screen.Cycle(1);
                Assert.That(_screen.HasChanges, Is.True);

                TimeScaleArbiter.Pause = new OpenPause();
                _screen.HandleKeyUnlessPaused(KeyDown(KeyCode.Escape));

                Assert.That(_screen.HasChanges, Is.True, "Escape in the pause screen does not drop the draft");
            }
            finally
            {
                TimeScaleArbiter.Pause = before;
            }
        }

        [Test]
        public void KeysOfTheFrameThePauseClosedAreIgnored()
        {
            var before = TimeScaleArbiter.Pause;
            try
            {
                ArenaSignals.Loadout.Publish(NewCareer());
                _screen.Attach();
                _screen.Cycle(1);
                TimeScaleArbiter.Pause = null;
                typeof(LoadoutScreen).GetField("_lastPausedFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(_screen, Time.frameCount);

                _screen.HandleKeyUnlessPaused(KeyDown(KeyCode.Escape));
                Assert.That(_screen.HasChanges, Is.True, "the closing frame is skipped");

                typeof(LoadoutScreen).GetField("_lastPausedFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(_screen, -1);
                _screen.HandleKeyUnlessPaused(KeyDown(KeyCode.Escape));
                Assert.That(_screen.HasChanges, Is.False, "a later frame reverts the draft");
            }
            finally
            {
                TimeScaleArbiter.Pause = before;
            }
        }

        private static Event KeyDown(KeyCode key)
        {
            return new Event { type = EventType.KeyDown, keyCode = key };
        }

        private sealed class OpenPause : GameKit.Runtime.IPauseState
        {
            public bool IsOpen => true;
        }

        private static Career NewCareer()
        {
            return new Career(Content.Default, ArenaTournament.Default, Holdings.Starter);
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

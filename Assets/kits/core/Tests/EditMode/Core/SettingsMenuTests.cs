using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SettingsMenuTests
    {
        private static readonly string[] _openCloseEvents = { "opened", "page Pause->Volume", "page Volume->Pause", "closed" };
        private static readonly string[] _bindingPageIds = { "binding.Fire.keyboardMouse", "binding.Fire.gamepad", "binding.Walk.up.keyboardMouse", "reset", "back" };
        private static readonly string[] _topIds = { "resume", "volume", "controls", "bindings" };
        private static readonly string[] _openedEvents = { "opened" };
        private static readonly string[] _volumeChanged = { "master", "music", "muteMaster" };
        private static readonly string[] _resetBackIds = { "reset", "back" };
        private static readonly string[] _fireKeyChanged = { "binding.Fire.keyboardMouse" };
        private static readonly RebindSlot _fireKey = new RebindSlot("Fire", InputDeviceKind.KeyboardMouse);
        private static readonly RebindSlot _firePad = new RebindSlot("Fire", InputDeviceKind.Gamepad);
        private static readonly RebindSlot _walkUpKey = new RebindSlot("Walk", InputDeviceKind.KeyboardMouse, "up");

        private FakeBindings _bindings;
        private SettingsMenu _menu;
        private List<string> _events;
        private List<SettingsMenuSaveParts> _saves;
        private List<string> _changed;

        [SetUp]
        public void SetUp()
        {
            _bindings = new FakeBindings(_fireKey, _firePad, _walkUpKey);
            _menu = Create(SettingsMenuSpec.Default);
        }

        [Test]
        public void OpeningStartsOnThePausePageAtTheFirstItem()
        {
            Assert.That(_menu.Open(), Is.True);
            Assert.That(_menu.Open(), Is.False);

            Assert.That(_menu.IsOpen, Is.True);
            Assert.That(_menu.Page, Is.EqualTo(SettingsMenuPage.Pause));
            Assert.That(_menu.Focus, Is.EqualTo(0));
            Assert.That(Ids(), Is.EqualTo(_topIds));
            Assert.That(_events, Is.EqualTo(_openedEvents));
        }

        [Test]
        public void MovingWrapsAroundBothEnds()
        {
            _menu.Open();

            Assert.That(_menu.Move(-1), Is.True);
            Assert.That(_menu.Focus, Is.EqualTo(3));
            Assert.That(_menu.Move(1), Is.True);
            Assert.That(_menu.Focus, Is.EqualTo(0));
            Assert.That(_menu.Move(2), Is.True);
            Assert.That(_menu.Focus, Is.EqualTo(2));
            Assert.That(_menu.Move(0), Is.False);
        }

        [Test]
        public void NothingMovesWhileClosed()
        {
            Assert.That(_menu.Move(1), Is.False);
            Assert.That(_menu.Adjust(1), Is.False);
            Assert.That(_menu.Back(), Is.False);
            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.None));
            Assert.That(_menu.Focus, Is.EqualTo(MenuFocus.None));
            Assert.That(_menu.Items, Is.Empty);
        }

        [Test]
        public void TheVolumeStopsAtTheUpperAndLowerEndsOfItsRange()
        {
            OpenPage(SettingsMenuPage.Volume);
            var master = Focus("master");
            var range = VolumeSettings.VolumeRange;

            Assert.That(_menu.ValueOf(master), Is.EqualTo(range.Max));
            Assert.That(_menu.Adjust(1), Is.False, "already at the top");
            Assert.That(_menu.Adjust(-1), Is.True);
            Assert.That(_menu.ValueOf(master), Is.EqualTo(range.Max - SettingsMenuSpec.DefaultVolumeStep));

            var steps = 0;
            while (_menu.Adjust(-1))
            {
                steps++;
            }

            Assert.That(_menu.ValueOf(master), Is.EqualTo(range.Min));
            Assert.That(steps, Is.EqualTo(((range.Max - range.Min) / SettingsMenuSpec.DefaultVolumeStep) - 1));
            Assert.That(_menu.Adjust(-1), Is.False, "already at the bottom");
            Assert.That(_menu.Volume.VolumePercent(VolumeChannel.Master), Is.EqualTo(range.Min));
        }

        [Test]
        public void AStepThatOvershootsStopsAtTheEnd()
        {
            var spec = new SettingsMenuSpec(new[]
            {
                new SettingsMenuPageSpec(SettingsMenuPage.Controls, new[]
                {
                    SettingsMenuItem.ControlItem("fov", "fov", ControlValue.FieldOfView, 7),
                }),
            });
            _menu = Create(spec);
            OpenPage(SettingsMenuPage.Controls);
            var fov = Focus("fov");
            var range = ControlSettings.Default.Range(ControlValue.FieldOfView);

            Assert.That(_menu.RangeOf(fov).Min, Is.EqualTo(range.Min));
            Assert.That(_menu.RangeOf(fov).Max, Is.EqualTo(range.Max));
            while (_menu.Adjust(1))
            {
            }

            Assert.That(_menu.ValueOf(fov), Is.EqualTo(range.Max));
            while (_menu.Adjust(-1))
            {
            }

            Assert.That(_menu.ValueOf(fov), Is.EqualTo(range.Min));
        }

        [Test]
        public void AnAccessibilityValueUsesItsOwnRange()
        {
            OpenPage(SettingsMenuPage.Controls);
            var text = Focus("textScale");
            var range = AccessibilitySettings.RangeOf(AccessibilityValue.TextScale);

            while (_menu.Adjust(1))
            {
            }

            Assert.That(_menu.ValueOf(text), Is.EqualTo(range.Max));
            Assert.That(_menu.Controls.Accessibility.Get(AccessibilityValue.TextScale), Is.EqualTo(range.Max));
            while (_menu.Adjust(-1))
            {
            }

            Assert.That(_menu.ValueOf(text), Is.EqualTo(range.Min));
        }

        [Test]
        public void TogglesFlipOnDecideAndStopAtTheEndOnAdjust()
        {
            OpenPage(SettingsMenuPage.Controls);
            var invert = Focus("invertLookY");

            Assert.That(_menu.IsOn(invert), Is.False);
            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.Toggled));
            Assert.That(_menu.Controls.InvertLookY, Is.True);
            Assert.That(_menu.Adjust(1), Is.False);
            Assert.That(_menu.Adjust(-1), Is.True);
            Assert.That(_menu.Controls.InvertLookY, Is.False);

            var reduce = Focus("reduceMotion");
            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.Toggled));
            Assert.That(_menu.IsOn(reduce), Is.True);
            Assert.That(_menu.Controls.Accessibility.ReduceMotion, Is.True);
        }

        [Test]
        public void ResetPutsOnlyThisPagesValuesBack()
        {
            OpenPage(SettingsMenuPage.Controls);
            Focus("invertLookY");
            _menu.Decide();
            _menu.Back();
            Assert.That(_menu.Page, Is.EqualTo(SettingsMenuPage.Pause));
            Focus("volume");
            _menu.Decide();
            Focus("master");
            _menu.Adjust(-1);
            Focus("music");
            _menu.Adjust(-1);
            _menu.Adjust(-1);
            Focus("muteMaster");
            _menu.Decide();
            _changed.Clear();

            Focus("reset");
            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.Reset));

            Assert.That(_menu.Volume, Is.EqualTo(_menu.VolumeDefaults));
            Assert.That(_changed, Is.EqualTo(_volumeChanged));
            Assert.That(_menu.Controls.InvertLookY, Is.True, "the controls page was not reset");
            Assert.That(_menu.ResetPage(), Is.False, "nothing is left to reset");
        }

        [Test]
        public void ResetOnTheBindingsPageResetsTheBindings()
        {
            OpenPage(SettingsMenuPage.Bindings);
            Focus("reset");

            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.Reset));

            Assert.That(_bindings.Resets, Is.EqualTo(1));
            Assert.That(_menu.Unsaved, Is.EqualTo(SettingsMenuSaveParts.Bindings));
        }

        [Test]
        public void ChangesAreSavedOnceWhenLeavingThePage()
        {
            OpenPage(SettingsMenuPage.Volume);
            Focus("master");
            _menu.Adjust(-1);
            _menu.Adjust(-1);

            Assert.That(_saves, Is.Empty, "not saved while still on the page");
            Assert.That(_menu.Unsaved, Is.EqualTo(SettingsMenuSaveParts.Volume));

            Assert.That(_menu.Back(), Is.True);
            Assert.That(_saves, Is.EqualTo(new[] { SettingsMenuSaveParts.Volume }));
            Assert.That(_menu.Unsaved, Is.EqualTo(SettingsMenuSaveParts.None));

            Assert.That(_menu.Back(), Is.True);
            Assert.That(_saves, Has.Count.EqualTo(1), "nothing changed on the pause page");
        }

        [Test]
        public void ClosingFromADeeperPageSavesToo()
        {
            OpenPage(SettingsMenuPage.Controls);
            Focus("rumble");
            _menu.Decide();

            Assert.That(_menu.Close(), Is.True);

            Assert.That(_saves, Is.EqualTo(new[] { SettingsMenuSaveParts.Controls }));
            Assert.That(_menu.IsOpen, Is.False);
            Assert.That(_events[_events.Count - 1], Is.EqualTo("closed"));
        }

        [Test]
        public void BackOnThePausePageClosesTheMenu()
        {
            OpenPage(SettingsMenuPage.Volume);

            Assert.That(_menu.Back(), Is.True);
            Assert.That(_menu.Back(), Is.True);

            Assert.That(_menu.IsOpen, Is.False);
            Assert.That(_events, Is.EqualTo(_openCloseEvents));
        }

        [Test]
        public void GoingBackReturnsToTheItemThatOpenedThePage()
        {
            _menu.Open();
            Focus("controls");
            _menu.Decide();
            _menu.Move(3);

            _menu.Back();

            Assert.That(_menu.FocusedItem.Id, Is.EqualTo("controls"));
        }

        [Test]
        public void ResumeClosesAndCommandIsLeftToTheGame()
        {
            var spec = new SettingsMenuSpec(new[]
            {
                new SettingsMenuPageSpec(SettingsMenuPage.Pause, new[]
                {
                    SettingsMenuItem.Resume("resume", "menu.resume"),
                    SettingsMenuItem.Command("toTitle", "menu.toTitle"),
                }),
            });
            _menu = Create(spec);
            _menu.Open();

            Focus("toTitle");
            var command = _menu.Decide();
            Assert.That(command.Action, Is.EqualTo(SettingsMenuAction.Command));
            Assert.That(command.Item.Id, Is.EqualTo("toTitle"));
            Assert.That(_menu.IsOpen, Is.True);

            Focus("resume");
            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.Resumed));
            Assert.That(_menu.IsOpen, Is.False);
        }

        [Test]
        public void TheBindingsPageListsEverySlot()
        {
            OpenPage(SettingsMenuPage.Bindings);

            Assert.That(Ids(), Is.EqualTo(_bindingPageIds));
            Assert.That(_menu.Items[0].LabelKey, Is.EqualTo("settingsMenu.binding.Fire"));
            Assert.That(_menu.Items[1].Slot, Is.EqualTo(_firePad));
            Assert.That(_menu.Items[2].LabelKey, Is.EqualTo("settingsMenu.binding.Walk.up"));
        }

        [Test]
        public void WithoutBindingsThePageHasOnlyItsOtherItems()
        {
            _bindings = null;
            _menu = Create(SettingsMenuSpec.Default);

            OpenPage(SettingsMenuPage.Bindings);

            Assert.That(Ids(), Is.EqualTo(_resetBackIds));
            Assert.That(_menu.ConflictsOf(_fireKey), Is.Empty);
        }

        [Test]
        public void MovingAndBackAreIgnoredWhileWaitingForABinding()
        {
            OpenPage(SettingsMenuPage.Bindings);
            var fire = Focus("binding.Fire.keyboardMouse");

            var decision = _menu.Decide();

            Assert.That(decision.Action, Is.EqualTo(SettingsMenuAction.AwaitingBinding));
            Assert.That(_menu.IsAwaitingBinding, Is.True);
            Assert.That(_menu.AwaitingSlot, Is.EqualTo(_fireKey));
            Assert.That(_menu.Back(), Is.False);
            Assert.That(_menu.Move(1), Is.False);
            Assert.That(_menu.Select(3), Is.False);
            Assert.That(_menu.OpenPage(SettingsMenuPage.Pause), Is.False);
            Assert.That(_menu.ResetPage(), Is.False);
            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.None));
            Assert.That(_menu.Page, Is.EqualTo(SettingsMenuPage.Bindings));
            Assert.That(_menu.FocusedItem, Is.SameAs(fire));
            Assert.That(_bindings.Started, Is.EqualTo(new[] { _fireKey }));

            _bindings.Finish(new RebindResult(_fireKey, true, null, "<Keyboard>/f", "<Keyboard>/g", Array.Empty<BindingConflict>()));

            Assert.That(_menu.IsAwaitingBinding, Is.False);
            Assert.That(_changed, Is.EqualTo(_fireKeyChanged));
            Assert.That(_menu.LastRebind.Path, Is.EqualTo("<Keyboard>/g"));
            Assert.That(_menu.Back(), Is.True);
            Assert.That(_saves, Is.EqualTo(new[] { SettingsMenuSaveParts.Bindings }));
        }

        [Test]
        public void ACancelledRebindChangesNothing()
        {
            OpenPage(SettingsMenuPage.Bindings);
            Focus("binding.Fire.gamepad");
            _menu.Decide();

            Assert.That(_menu.CancelRebind(), Is.True);

            Assert.That(_bindings.Cancels, Is.EqualTo(1));
            Assert.That(_menu.IsAwaitingBinding, Is.False);
            Assert.That(_menu.LastRebind.Completed, Is.False);
            Assert.That(_changed, Is.Empty);
            Assert.That(_menu.Unsaved, Is.EqualTo(SettingsMenuSaveParts.None));
        }

        [Test]
        public void ClosingWhileWaitingCancelsTheRebind()
        {
            OpenPage(SettingsMenuPage.Bindings);
            Focus("binding.Fire.gamepad");
            _menu.Decide();

            Assert.That(_menu.Close(), Is.True);

            Assert.That(_bindings.Cancels, Is.EqualTo(1));
            Assert.That(_menu.IsAwaitingBinding, Is.False);
        }

        [Test]
        public void ALateResultFromAnEarlierRebindIsIgnored()
        {
            OpenPage(SettingsMenuPage.Bindings);
            Focus("binding.Fire.keyboardMouse");
            _menu.Decide();
            var late = _bindings.Pending;
            _bindings.SilentCancel = true;
            _menu.CancelRebind();
            Focus("binding.Fire.gamepad");
            _menu.Decide();

            late(new RebindResult(_fireKey, true, null, "<Keyboard>/f", "<Keyboard>/g", Array.Empty<BindingConflict>()));

            Assert.That(_menu.IsAwaitingBinding, Is.True);
            Assert.That(_menu.AwaitingSlot, Is.EqualTo(_firePad));
            Assert.That(_changed, Is.Empty);
        }

        [Test]
        public void ARebindThatCannotStartDoesNotWait()
        {
            _bindings.Refuse = true;
            OpenPage(SettingsMenuPage.Bindings);
            Focus("binding.Fire.keyboardMouse");

            Assert.That(_menu.Decide().Action, Is.EqualTo(SettingsMenuAction.None));
            Assert.That(_menu.IsAwaitingBinding, Is.False);
            Assert.That(_menu.Back(), Is.True);
        }

        [Test]
        public void ConflictsComeFromTheBindings()
        {
            var conflict = new BindingConflict("Use", null, 4);
            _bindings.Conflicts[_fireKey] = new[] { conflict };

            Assert.That(_menu.ConflictsOf(_fireKey), Is.EqualTo(new[] { conflict }));
            Assert.That(_menu.ConflictsOf(_firePad), Is.Empty);
        }

        [Test]
        public void LoadingIsRefusedWhileOpen()
        {
            var quiet = VolumeSettings.Default.WithVolume(VolumeChannel.Music, 30);
            _menu.Load(quiet, ControlSettings.Default);
            Assert.That(_menu.Volume, Is.SameAs(quiet));

            _menu.Open();

            Assert.Throws<InvalidOperationException>(() => _menu.Load(VolumeSettings.Default, ControlSettings.Default));
        }

        [Test]
        public void ValuesAreOnlyReadFromItemsThatHaveThem()
        {
            var resume = SettingsMenuSpec.Default.PageOf(SettingsMenuPage.Pause).Items[0];

            Assert.Throws<ArgumentException>(() => _menu.ValueOf(resume));
            Assert.Throws<ArgumentException>(() => _menu.RangeOf(resume));
            Assert.Throws<ArgumentException>(() => _menu.IsOn(resume));
            Assert.Throws<ArgumentNullException>(() => _menu.ValueOf(null));
        }

        [Test]
        public void TheSaveWhenLeavingFollowsTheKindOfItem()
        {
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Volume), Is.EqualTo(SettingsMenuSaveParts.Volume));
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Mute), Is.EqualTo(SettingsMenuSaveParts.Volume));
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Control), Is.EqualTo(SettingsMenuSaveParts.Controls));
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Accessibility), Is.EqualTo(SettingsMenuSaveParts.Controls));
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Toggle), Is.EqualTo(SettingsMenuSaveParts.Controls));
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Binding), Is.EqualTo(SettingsMenuSaveParts.Bindings));
            Assert.That(SettingsMenu.PartOf(SettingsMenuItemKind.Resume), Is.EqualTo(SettingsMenuSaveParts.None));
        }

        [Test]
        public void TheDefaultsAreTheConfiguredOnes()
        {
            var defaults = VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 40);
            _menu = new SettingsMenu(SettingsMenuSpec.Default, VolumeSettings.Default, defaults, ControlSettings.Default, ControlSettings.Default);
            OpenPage(SettingsMenuPage.Volume);

            _menu.ResetPage();

            Assert.That(_menu.Volume.VolumePercent(VolumeChannel.Effects), Is.EqualTo(40));
        }

        private SettingsMenu Create(SettingsMenuSpec spec)
        {
            var menu = new SettingsMenu(spec, VolumeSettings.Default, VolumeSettings.Default, ControlSettings.Default, ControlSettings.Default, _bindings);
            _events = new List<string>();
            _saves = new List<SettingsMenuSaveParts>();
            _changed = new List<string>();
            menu.Opened += () => _events.Add("opened");
            menu.Closed += () => _events.Add("closed");
            menu.PageChanged += (from, to) => _events.Add("page " + from + "->" + to);
            menu.SaveRequested += _saves.Add;
            menu.ValueChanged += item => _changed.Add(item.Id);
            return menu;
        }

        private void OpenPage(SettingsMenuPage page)
        {
            _menu.Open();
            if (page != SettingsMenuPage.Pause)
            {
                Assert.That(_menu.OpenPage(page), Is.True);
            }
        }

        private SettingsMenuItem Focus(string id)
        {
            for (var i = 0; i < _menu.Items.Count; i++)
            {
                if (_menu.Items[i].Id == id)
                {
                    _menu.Select(i);
                    Assert.That(_menu.FocusedItem.Id, Is.EqualTo(id));
                    return _menu.Items[i];
                }
            }

            Assert.Fail("no item '" + id + "' on the " + _menu.Page + " page");
            return null;
        }

        private string[] Ids()
        {
            var ids = new string[_menu.Items.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = _menu.Items[i].Id;
            }

            return ids;
        }

        private sealed class FakeBindings : ISettingsMenuBindings
        {
            public FakeBindings(params RebindSlot[] slots)
            {
                RebindSlots = slots;
            }

            public IReadOnlyList<RebindSlot> RebindSlots { get; }

            public List<RebindSlot> Started { get; } = new List<RebindSlot>();

            public Dictionary<RebindSlot, BindingConflict[]> Conflicts { get; } = new Dictionary<RebindSlot, BindingConflict[]>();

            public Action<RebindResult> Pending { get; private set; }

            public int Cancels { get; private set; }

            public int Resets { get; private set; }

            public bool Refuse { get; set; }

            public bool SilentCancel { get; set; }

            private RebindSlot _slot;

            public bool StartRebind(RebindSlot slot, Action<RebindResult> finished)
            {
                if (Refuse)
                {
                    return false;
                }

                Started.Add(slot);
                _slot = slot;
                Pending = finished;
                return true;
            }

            public void CancelRebind()
            {
                Cancels++;
                var pending = Pending;
                Pending = null;
                if (!SilentCancel && pending != null)
                {
                    pending(new RebindResult(_slot, false, null, "<Keyboard>/f", "<Keyboard>/f", Array.Empty<BindingConflict>()));
                }
            }

            public void ResetAll()
            {
                Resets++;
            }

            public IReadOnlyList<BindingConflict> FindConflicts(RebindSlot slot)
            {
                return Conflicts.TryGetValue(slot, out var found) ? found : Array.Empty<BindingConflict>();
            }

            public void Finish(RebindResult result)
            {
                var pending = Pending;
                Pending = null;
                pending(result);
            }
        }
    }
}

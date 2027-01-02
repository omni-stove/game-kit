using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // 機器の入力に頼らないよう、読んだ操作を SettingsMenuInput で渡し、フレームの番号と時間もテストが進める。
    public sealed class SettingsMenuPresenterTests
    {
        private const string MapName = "Hero";
        private const string Prefix = "GameKit.Tests.SettingsMenuScreen";
        private const int ResumeRow = 0;
        private const int VolumeRow = 1;
        private const int ControlsRow = 2;
        private const int BindingsRow = 3;
        private const int ToTitleRow = 4;
        private const int PhotoRow = 5;

        private static readonly Rect _bounds = new Rect(0f, 0f, 1280f, 720f);
        private static readonly Vector2 _up = new Vector2(0f, 1f);
        private static readonly Vector2 _down = new Vector2(0f, -1f);
        private static readonly Vector2 _left = new Vector2(-1f, 0f);
        private static readonly Vector2 _right = new Vector2(1f, 0f);

        private readonly List<string> _commands = new List<string>();
        private float _timeScaleBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private InputActionAsset _asset;
        private GameObject _go;
        private SettingsMenuHost _host;
        private PendingRebinds _rebinds;
        private SettingsMenuPresenter _presenter;
        private StandInSettingsMenuView _view;
        private StandInConfirmDialogView _confirm;
        private int _created;
        private int _frame;
        private float _time;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();
            _commands.Clear();
            _created = 0;
            _frame = 1;
            _time = 10f;

            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _asset.name = "SettingsMenuPresenterTestActions";
            _asset.AddControlScheme(PlayerBindings.KeyboardMouseGroup);
            _asset.AddControlScheme(PlayerBindings.GamepadGroup);
            var hero = _asset.AddActionMap(MapName);
            var fire = hero.AddAction("Fire", InputActionType.Button);
            fire.AddBinding("<Keyboard>/f", groups: PlayerBindings.KeyboardMouseGroup);
            fire.AddBinding("<Gamepad>/rightTrigger", groups: PlayerBindings.GamepadGroup);
            var pause = hero.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape", groups: PlayerBindings.KeyboardMouseGroup);

            var spec = new SettingsMenuSpec(
                new[]
                {
                    new SettingsMenuPageSpec(SettingsMenuPage.Pause, new[]
                    {
                        SettingsMenuItem.Resume("resume", "settingsMenu.resume"),
                        SettingsMenuItem.Open("volume", "settingsMenu.volume", SettingsMenuPage.Volume),
                        SettingsMenuItem.Open("controls", "settingsMenu.controls", SettingsMenuPage.Controls),
                        SettingsMenuItem.Open("bindings", "settingsMenu.bindings", SettingsMenuPage.Bindings),
                        SettingsMenuItem.Command("toTitle", "menu.toTitle", true),
                        SettingsMenuItem.Command("photo", "menu.photo"),
                    }),
                },
                keepEnabled: new[] { MapName + "/Pause" });

            _go = new GameObject("SettingsMenuPresenterTests");
            _host = _go.AddComponent<SettingsMenuHost>();
            _host.Use(spec);
            var bindingOptions = new PlayerBindingsOptions(MapName);
            _rebinds = new PendingRebinds();
            _host.Configure(new SettingsMenuHostOptions(Prefix, _asset, bindingOptions, rebinds: _rebinds));
            _host.CommandChosen += item => _commands.Add(item.Id);

            _presenter = new SettingsMenuPresenter(
                _host,
                () =>
                {
                    _created++;
                    _view = _go.AddComponent<StandInSettingsMenuView>();
                    return _view;
                },
                () =>
                {
                    _confirm = _go.AddComponent<StandInConfirmDialogView>();
                    return _confirm;
                },
                () => _frame);
            _presenter.Use(null, () => GameLanguage.English);
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            if (_host != null)
            {
                _host.Close();
            }

            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_asset);
            DeleteSaved();
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void TheViewIsMadeOnlyWhenThePauseOpensIt()
        {
            Assert.That(_created, Is.Zero);

            Assert.That(Send(pause: true), Is.True);

            Assert.That(_host.IsOpen, Is.True);
            Assert.That(_created, Is.EqualTo(1));
            Assert.That(_view.IsVisible, Is.True);
            Assert.That(_view.Title, Is.EqualTo("Paused"));
            Assert.That(_view.Labels[ResumeRow], Is.EqualTo("Resume"));
            Assert.That(_view.Labels[VolumeRow], Is.EqualTo("Volume"));
            Assert.That(_view.Selected, Is.EqualTo(ResumeRow));
            Assert.That(_presenter.Screens.TopId, Is.EqualTo(SettingsMenuPresenter.ScreenId));
        }

        [Test]
        public void AKeyNoTableHasIsShownAsItIs()
        {
            Send(pause: true);

            Assert.That(_view.Labels[ToTitleRow], Is.EqualTo("menu.toTitle"));
        }

        [Test]
        public void TheGameTableIsReadBeforeTheCoreOne()
        {
            var table = new StringTable(new Dictionary<string, string> { ["settingsMenu.resume"] = "Back to it" });
            _presenter.Use(() => table, () => GameLanguage.English);

            Send(pause: true);

            Assert.That(_view.Labels[ResumeRow], Is.EqualTo("Back to it"));
            Assert.That(_view.Labels[VolumeRow], Is.EqualTo("Volume"), "keys the game leaves out come from the core table");
        }

        [Test]
        public void TheWordsFollowTheLanguage()
        {
            var language = GameLanguage.Japanese;
            _presenter.Use(null, () => language);
            Send(pause: true);

            Assert.That(_view.Title, Is.EqualTo("ポーズ"));
            Assert.That(_view.Labels[ResumeRow], Is.EqualTo("ゲームに戻る"));

            language = GameLanguage.English;
            _presenter.Refresh();

            Assert.That(_view.Title, Is.EqualTo("Paused"));
            Assert.That(_view.Labels[ResumeRow], Is.EqualTo("Resume"));
        }

        [Test]
        public void TheKeysChangeAVolumeAndLeavingSavesIt()
        {
            Send(pause: true);
            Tap(_down);
            Assert.That(_view.Selected, Is.EqualTo(VolumeRow));

            Send(submit: true);
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Volume));
            Assert.That(_view.Title, Is.EqualTo("Volume"));
            var master = _host.Menu.Items[0];
            var before = _host.Menu.ValueOf(master);
            var expected = _host.Menu.RangeOf(master).Clamp(before - master.Step);
            Assume.That(expected, Is.Not.EqualTo(before));

            Tap(_left);

            Assert.That(_host.Menu.ValueOf(master), Is.EqualTo(expected));
            Assert.That(_view.Values[0], Is.EqualTo(expected.ToString(System.Globalization.CultureInfo.InvariantCulture)));

            Send(cancel: true);
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Pause));
            Send(cancel: true);

            Assert.That(_host.IsOpen, Is.False);
            Assert.That(_view.IsVisible, Is.False);
            var saved = new VolumeSettingsStore(new SettingsMenuKeys(Prefix).Volume, VolumeSettings.Default).Load();
            Assert.That(saved.VolumePercent(VolumeChannel.Master), Is.EqualTo(expected));
        }

        [Test]
        public void HoldingADirectionRepeatsAfterTheDelay()
        {
            Send(pause: true);

            SendAt(0f, _down);
            Assert.That(_view.Selected, Is.EqualTo(1));
            SendAt(0.1f, _down);
            Assert.That(_view.Selected, Is.EqualTo(1), "before the delay");
            SendAt(SettingsMenuPresenter.DefaultRepeatDelay + 0.01f, _down);
            Assert.That(_view.Selected, Is.EqualTo(2));
            SendAt(SettingsMenuPresenter.DefaultRepeatDelay + 0.05f, _down);
            Assert.That(_view.Selected, Is.EqualTo(2), "before the interval");
            SendAt(SettingsMenuPresenter.DefaultRepeatDelay + SettingsMenuPresenter.DefaultRepeatInterval + 0.02f, _down);
            Assert.That(_view.Selected, Is.EqualTo(3));
        }

        [Test]
        public void ClosingAndTheGamePauseOnTheSameFrameDoNotOpenItAgain()
        {
            Send(pause: true);
            _frame++;

            Assert.That(_presenter.Handle(Input(cancel: true, pause: true)), Is.True);
            Assert.That(_host.IsOpen, Is.False);

            // ゲームが同じフレームに同じキーの Pause を読んで開き直す。
            _host.Open();

            Assert.That(_host.IsOpen, Is.False);
            Assert.That(_view.IsVisible, Is.False);

            _frame++;
            Assert.That(_host.Open(), Is.True);
            Assert.That(_host.IsOpen, Is.True);
        }

        [Test]
        public void ATogglingOnTheFrameThePauseOpenedItLeavesItOpen()
        {
            Send(pause: true);

            Assert.That(_host.Toggle(), Is.True);

            Assert.That(_host.IsOpen, Is.True);
        }

        [Test]
        public void ADirectCloseOnTheFrameThePauseOpenedItLeavesItOpen()
        {
            Send(pause: true);

            Assert.That(_host.Close(), Is.True);

            Assert.That(_host.IsOpen, Is.True);
        }

        [Test]
        public void ATogglingOnTheNextFrameClosesIt()
        {
            Send(pause: true);
            _frame++;

            Assert.That(_host.Toggle(), Is.True);

            Assert.That(_host.IsOpen, Is.False);
        }

        [Test]
        public void APauseOnTheFrameTheGameClosedItDoesNotOpenItAgain()
        {
            Send(pause: true);
            _frame++;
            _host.Close();

            Assert.That(_presenter.Handle(Input(pause: true)), Is.False);
            Assert.That(_host.IsOpen, Is.False);

            Send(pause: true);
            Assert.That(_host.IsOpen, Is.True);
        }

        [Test]
        public void ThePressThatOpenedItDoesNotCloseIt()
        {
            _frame++;
            _host.Open();

            Assert.That(_presenter.Handle(Input(cancel: true, pause: true)), Is.False);
            Assert.That(_host.IsOpen, Is.True);

            Send(cancel: true);
            Assert.That(_host.IsOpen, Is.False);
        }

        [Test]
        public void WhileWaitingForAKeyNothingElseIsTaken()
        {
            Send(pause: true);
            _host.Select(BindingsRow);
            Send(submit: true);
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Bindings));
            Assert.That(_view.Labels[0], Is.EqualTo("settingsMenu.binding.Fire"), "a binding label the tables lack stays a key");
            Assert.That(_view.Values[0], Does.StartWith("Keyboard"));
            Assert.That(_view.Values[1], Does.StartWith("Gamepad"));

            Send(submit: true);

            Assert.That(_host.Menu.IsAwaitingBinding, Is.True);
            Assert.That(_view.Current.AwaitingBinding, Is.True);
            Assert.That(_view.Current.AcceptsInput, Is.False);
            Assert.That(_view.Waiting, Is.EqualTo("Press a key or button to assign"));
            Assert.That(_view.Values[0], Is.EqualTo("Press a key or button to assign"));

            Send(cancel: true);
            Send(pause: true);
            Tap(_down);
            Click(_view.RowRect(_bounds, 1).center);

            Assert.That(_host.Menu.IsAwaitingBinding, Is.True);
            Assert.That(_host.IsOpen, Is.True);
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Bindings));
            Assert.That(_view.Selected, Is.EqualTo(0));

            _rebinds.Finish(false);
            Send();

            Assert.That(_view.Current.AwaitingBinding, Is.False, "a rebind that changed nothing is shown as finished too");
            Assert.That(_presenter.Handle(Input(cancel: true)), Is.False, "the key that finished the wait does not go back");
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Bindings));

            Send();
            Send(cancel: true);
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Pause));
        }

        [Test]
        public void AMarkedCommandAsksFirstAndNoLeavesItAlone()
        {
            Send(pause: true);
            _host.Select(ToTitleRow);

            Send(submit: true);

            Assert.That(_commands, Is.Empty);
            Assert.That(_presenter.Dialog.IsOpen, Is.True);
            Assert.That(_view.Current.AcceptsInput, Is.False);
            Assert.That(_confirm.IsVisible, Is.True);
            Assert.That(_confirm.Question, Is.EqualTo("Are you sure?"));
            Assert.That(_confirm.Yes, Is.EqualTo("Yes"));
            Assert.That(_confirm.Selected, Is.EqualTo(ConfirmAnswer.No), "an irreversible command starts on no");

            Send(submit: true);

            Assert.That(_commands, Is.Empty);
            Assert.That(_presenter.Dialog.IsOpen, Is.False);
            Assert.That(_host.IsOpen, Is.True);
            Assert.That(_view.Current.AcceptsInput, Is.True);

            Send(submit: true);
            Tap(_up);
            Send(submit: true);

            Assert.That(_commands, Is.EqualTo(new[] { "toTitle" }));
        }

        [Test]
        public void AnUnmarkedCommandRunsAtOnce()
        {
            Send(pause: true);
            _host.Select(PhotoRow);

            Send(submit: true);

            Assert.That(_commands, Is.EqualTo(new[] { "photo" }));
            Assert.That(_presenter.Dialog.IsOpen, Is.False);
        }

        [Test]
        public void ACommandCanAskItsOwnQuestion()
        {
            var table = new StringTable(new Dictionary<string, string> { ["menu.toTitle.confirm"] = "Return to the title?" });
            _presenter.Use(() => table, () => GameLanguage.English);
            Send(pause: true);
            _host.Select(ToTitleRow);

            Send(submit: true);

            Assert.That(_confirm.Question, Is.EqualTo("Return to the title?"));
        }

        [Test]
        public void ClosingWhileAskingAnswersNo()
        {
            Send(pause: true);
            _host.Select(ToTitleRow);
            Send(submit: true);

            _host.Close();

            Assert.That(_presenter.Dialog.IsOpen, Is.False);
            Assert.That(_presenter.Screens.IsEmpty, Is.True);
            Assert.That(_confirm.IsVisible, Is.False);
            Assert.That(_commands, Is.Empty);
        }

        [Test]
        public void TheMousePointsStepsDecidesAndGoesBack()
        {
            Send(pause: true);
            _view.HandlePointer(_bounds, EventType.Repaint, Vector2.zero);

            _view.HandlePointer(_bounds, EventType.MouseMove, _view.RowRect(_bounds, VolumeRow).center);
            Assert.That(_view.Selected, Is.EqualTo(VolumeRow));

            Click(_view.RowRect(_bounds, VolumeRow).center);
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Volume));

            var master = _host.Menu.Items[0];
            var before = _host.Menu.ValueOf(master);
            var expected = _host.Menu.RangeOf(master).Clamp(before - master.Step);
            Click(_view.StepRect(_bounds, 0, -1).center);
            Assert.That(_host.Menu.ValueOf(master), Is.EqualTo(expected));

            Click(new Vector2(2f, 2f));
            Assert.That(_host.Menu.Page, Is.EqualTo(SettingsMenuPage.Pause));
        }

        [Test]
        public void TheViewFollowsTextScaleAndReduceMotion()
        {
            Send(pause: true);
            _host.Select(ControlsRow);
            Send(submit: true);
            Assert.That(_view.Current.TextScale, Is.EqualTo(1f));
            Assert.That(_view.Current.ReduceMotion, Is.False);

            _host.Select(RowOf("textScale"));
            Tap(_right);
            Assert.That(_view.Current.TextScale, Is.GreaterThan(1f));

            _host.Select(RowOf("reduceMotion"));
            Send(submit: true);
            Assert.That(_view.Current.ReduceMotion, Is.True);
        }

        [Test]
        public void ReducedMotionShowsTheViewAtOnce()
        {
            Assert.That(StandInSettingsMenuView.FadeAlpha(0f, false), Is.Zero);
            Assert.That(StandInSettingsMenuView.FadeAlpha(StandInSettingsMenuView.FadeSeconds / 2f, false), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(StandInSettingsMenuView.FadeAlpha(1f, false), Is.EqualTo(1f));
            Assert.That(StandInSettingsMenuView.FadeAlpha(0f, true), Is.EqualTo(1f));
        }

        [Test]
        public void UpDownMoveAndLeftRightAdjust()
        {
            Assert.That(SettingsMenuPresenter.DirectionOf(_up, out var axis), Is.EqualTo(-1));
            Assert.That(axis, Is.EqualTo(SettingsMenuPresenter.VerticalAxis));
            Assert.That(SettingsMenuPresenter.DirectionOf(_down, out axis), Is.EqualTo(1));
            Assert.That(SettingsMenuPresenter.DirectionOf(_right, out axis), Is.EqualTo(1));
            Assert.That(axis, Is.EqualTo(SettingsMenuPresenter.HorizontalAxis));
            Assert.That(SettingsMenuPresenter.DirectionOf(_left, out axis), Is.EqualTo(-1));
            Assert.That(SettingsMenuPresenter.DirectionOf(new Vector2(0.3f, 0.3f), out axis), Is.Zero, "inside the stick's play");
            Assert.That(axis, Is.EqualTo(SettingsMenuPresenter.NoAxis));
        }

        [Test]
        public void TheRepeatTimesMustBePositive()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _presenter.RepeatDelay = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => _presenter.RepeatInterval = float.NaN);
            Assert.Throws<ArgumentNullException>(() => new SettingsMenuPresenter(null, () => _view, () => _confirm));
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(Prefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
            PlayerPrefs.Save();
        }

        private SettingsMenuInput Input(Vector2 navigate = default, bool submit = false, bool cancel = false, bool pause = false)
        {
            return new SettingsMenuInput(navigate, submit, cancel, pause, _time);
        }

        // 1 フレーム進めてから渡す。
        private bool Send(Vector2 navigate = default, bool submit = false, bool cancel = false, bool pause = false)
        {
            _frame++;
            _time += 0.02f;
            return _presenter.Handle(Input(navigate, submit, cancel, pause));
        }

        private void SendAt(float seconds, Vector2 navigate)
        {
            _frame++;
            _presenter.Handle(new SettingsMenuInput(navigate, false, false, false, 100f + seconds));
        }

        // 倒して離す。
        private void Tap(Vector2 navigate)
        {
            Send(navigate);
            Send();
        }

        private void Click(Vector2 point)
        {
            _view.HandlePointer(_bounds, EventType.MouseDown, point);
            _view.HandlePointer(_bounds, EventType.MouseUp, point);
        }

        private int RowOf(string id)
        {
            var rows = _view.Current.Rows;
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].Id == id)
                {
                    return i;
                }
            }

            Assert.Fail("no row '" + id + "' on the " + _view.Current.Page + " page");
            return -1;
        }

        // 本物の入力待ちは機器からの入力が要るので、待ち始めたら知らせを持っておき、テストが Finish で終える。
        private sealed class PendingRebinds : ISettingsMenuBindings
        {
            private static readonly RebindSlot _fireKey = new RebindSlot("Fire", InputDeviceKind.KeyboardMouse);
            private static readonly RebindSlot _firePad = new RebindSlot("Fire", InputDeviceKind.Gamepad);

            private Action<RebindResult> _finished;
            private RebindSlot _slot;

            public IReadOnlyList<RebindSlot> RebindSlots { get; } = new[] { _fireKey, _firePad };

            public bool StartRebind(RebindSlot slot, Action<RebindResult> finished)
            {
                _slot = slot;
                _finished = finished;
                return true;
            }

            public void CancelRebind()
            {
                Finish(false);
            }

            public void ResetAll()
            {
            }

            public IReadOnlyList<BindingConflict> FindConflicts(RebindSlot slot)
            {
                return Array.Empty<BindingConflict>();
            }

            public void Finish(bool changed)
            {
                var finished = _finished;
                _finished = null;
                finished?.Invoke(new RebindResult(_slot, true, null, "<Keyboard>/f", changed ? "<Keyboard>/g" : "<Keyboard>/f", null));
            }
        }
    }
}

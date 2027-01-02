using System.Collections.Generic;
using Adv.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // ポーズの間に進行が止まり、閉じた後に押下を持ち込まないかを、Play と同じく Tick に操作を渡して見る。
    // 設定の画面はテストの頭の文字列で保存し、ゲームの本物の設定に触れない。
    public sealed class BootstrapPauseTests
    {
        private const string Prefix = "Adv.Tests.Pause";

        private readonly List<string> _logs = new List<string>();
        private readonly List<string> _sounds = new List<string>();
        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private float _timeScaleBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();

            _bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, null, camera);
            _bootstrap.UseSaves(new StorySaveSlots(new MemoryStorage(), new StorySaveSlotSpec(3, "pause-slot-")));
            _bootstrap.SoundCued += _sounds.Add;
            _logs.Clear();
            _sounds.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_bootstrap != null && _bootstrap.Settings != null)
            {
                _bootstrap.Settings.Close();
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            DeleteSaved();
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void WhilePausedTheLinesDoNotMoveAndThePressesAreNotCarriedOver()
        {
            var pause = new FakePause();
            _bootstrap.UsePause(pause);
            _bootstrap.Begin(TestNovel.Read());
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Window.Flow.IsWaitingForAdvance, Is.True);

            pause.IsOpen = true;
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.1"), "nothing moves while paused");
            Assert.That(_bootstrap.Window.enabled, Is.False, "typing and auto stop while paused");
            Assert.That(_sounds, Is.Empty);

            pause.IsOpen = false;
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.1"), "the press of the frame the pause closed is dropped");
            Assert.That(_bootstrap.Window.enabled, Is.True);

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.2"), "presses after it move on again");
        }

        [Test]
        public void WhilePausedTheStageDoesNotAnimate()
        {
            var pause = new FakePause();
            _bootstrap.UsePause(pause);
            _bootstrap.Begin(TestNovel.Read());
            NextLine();
            Assert.That(_bootstrap.Stage.EvidenceIcon, Is.Not.Null);

            pause.IsOpen = true;
            _bootstrap.Tick(null, _bootstrap.Look.EvidenceShowSeconds + 1f);
            Assert.That(_bootstrap.Stage.EvidenceIcon, Is.Not.Null, "the icon stays while paused");

            pause.IsOpen = false;
            _bootstrap.Tick(null, _bootstrap.Look.EvidenceShowSeconds + 1f);
            Assert.That(_bootstrap.Stage.EvidenceIcon, Is.Null);
        }

        [Test]
        public void PressingOnTheInvestigationWhilePausedPointsAtNothing()
        {
            var pause = new FakePause();
            _bootstrap.UsePause(pause);
            _bootstrap.Begin(TestTrial.Read());
            Assert.That(_bootstrap.PointedSpot, Is.Zero);

            pause.IsOpen = true;
            _bootstrap.TickPressAt(0.7f, 0.7f, 0f);
            Assert.That(_bootstrap.PointAt(0.7f, 0.7f), Is.False);
            pause.IsOpen = false;
            _bootstrap.TickPressAt(0.7f, 0.7f, 0f);

            Assert.That(_bootstrap.PointedSpot, Is.Zero);
            Assert.That(_bootstrap.Script, Is.Null, "nothing is examined");

            _bootstrap.TickPressAt(0.7f, 0.7f, 0f);
            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(1));
            Assert.That(_bootstrap.Script, Is.Not.Null);
        }

        [Test]
        public void TheSystemMenuOpensTheSettingsAndComesBackToTheSameRow()
        {
            var settings = CreateSettings();
            _bootstrap.Begin(TestNovel.Read());
            _bootstrap.UseSettings(settings);

            _bootstrap.Tick(NovelCommand.System, 0f);

            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.System));
            Assert.That(_bootstrap.MenuIds, Is.EqualTo(new[] { "save", Bootstrap.SettingsRow, "toTitle" }));
            var menu = (StandInListMenuView)_bootstrap.MenuView;
            Assert.That(menu.Labels, Is.EqualTo(new[] { ScreenKeys.DefaultSave, ScreenKeys.DefaultSettings, ScreenKeys.DefaultToTitle }));

            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(_bootstrap.MenuSelected, Is.EqualTo(1));
            _sounds.Clear();

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(settings.IsOpen, Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_sounds, Is.EqualTo(new[] { SoundKeys.Choose }));
            Assert.That(_logs, Does.Contain("[Adv] opened the settings from the system menu"));
            Assert.That(_bootstrap.SettingsPresenter.View, Is.InstanceOf<StandInSettingsMenuView>());

            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(settings.IsOpen, Is.True, "the case's keys do not reach the system menu while the settings are open");

            settings.Close();
            _bootstrap.Tick(NovelCommand.Down, 0f);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.System), "the system menu is still open");
            Assert.That(_bootstrap.MenuSelected, Is.EqualTo(1), "the press of the frame the settings closed is dropped");
            Assert.That(_bootstrap.MenuIds[_bootstrap.MenuSelected], Is.EqualTo(Bootstrap.SettingsRow));
            Assert.That(menu.Selected, Is.EqualTo(1));
            Assert.That(_bootstrap.Window.enabled, Is.False, "the line still waits for the system menu");
        }

        [Test]
        public void TheSettingsRowIsPassedOverLikeTheOtherRows()
        {
            _bootstrap.UseSettings(CreateSettings());
            _bootstrap.Begin(TestNovel.Read());
            _bootstrap.Tick(NovelCommand.System, 0f);

            var seen = new List<string>();
            for (var i = 0; i < 4; i++)
            {
                _bootstrap.Tick(NovelCommand.Down, 0f);
                seen.Add(_bootstrap.MenuIds[_bootstrap.MenuSelected]);
            }

            Assert.That(seen, Is.EqualTo(new[] { Bootstrap.SettingsRow, "toTitle", "save", Bootstrap.SettingsRow }));

            _bootstrap.Tick(NovelCommand.Up, 0f);
            _bootstrap.Tick(NovelCommand.Up, 0f);
            Assert.That(_bootstrap.MenuIds[_bootstrap.MenuSelected], Is.EqualTo("toTitle"), "moving up from the first row wraps to the last");

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.IsAtTitle, Is.True, "the rows after the settings row still do their own work");
        }

        [Test]
        public void TheSettingsRowStartsUnselectedEachTimeTheMenuOpens()
        {
            _bootstrap.UseSettings(CreateSettings());
            _bootstrap.Begin(TestNovel.Read());
            _bootstrap.Tick(NovelCommand.System, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(_bootstrap.MenuIds[_bootstrap.MenuSelected], Is.EqualTo(Bootstrap.SettingsRow));

            _bootstrap.Tick(NovelCommand.Cancel, 0f);
            Assert.That(_bootstrap.IsMenuOpen, Is.False);
            _bootstrap.Tick(NovelCommand.System, 0f);

            Assert.That(_bootstrap.MenuSelected, Is.Zero);
            Assert.That(_bootstrap.MenuIds[0], Is.EqualTo("save"));
        }

        [Test]
        public void ANewGameClosesTheSettingsAndLeavesNoStoppedTime()
        {
            var settings = CreateSettings();
            _bootstrap.UseSettings(settings);
            _bootstrap.Begin(TestNovel.Read());
            _bootstrap.Tick(NovelCommand.System, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(settings.IsOpen, Is.True);

            _bootstrap.NewGame();

            Assert.That(settings.IsOpen, Is.False);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            Assert.That(_bootstrap.IsMenuOpen, Is.False);

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.2"), "the new case takes presses at once");
        }

        private SettingsMenuHost CreateSettings()
        {
            var actions = Controls.Parse(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            _made.Add(actions);
            var settings = new GameObject("Settings").AddComponent<SettingsMenuHost>();
            _made.Add(settings.gameObject);
            settings.Configure(new SettingsMenuHostOptions(Prefix, actions, new PlayerBindingsOptions(Controls.MapName)));
            return settings;
        }

        private void NextLine()
        {
            var runner = _bootstrap.Novel.Runner;
            var index = runner.Index;
            for (var i = 0; i < 3 && _bootstrap.Novel != null && ReferenceEquals(_bootstrap.Novel.Runner, runner) && runner.Index == index; i++)
            {
                _bootstrap.Tick(NovelCommand.Advance, 0f);
            }
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(Prefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }

        private sealed class FakePause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}

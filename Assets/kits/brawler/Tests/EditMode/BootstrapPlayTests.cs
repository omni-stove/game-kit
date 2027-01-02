using System.Collections.Generic;
using System.Linq;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Brawler.Tests
{
    // Edit Mode では Awake・Start・Update が走らないので、Play と同じ順に呼ぶ。KitHost は消しても OnDestroy が走らないので、書き換える static な値を元に戻す。
    public sealed class BootstrapPlayTests
    {
        // 体力 4 の自機は、隣の雑魚の弱 (4) を一度もらうと倒れ、残りが 0 なのでそのまま負ける。
        private const string FrailTuning = "{ \"maxHealth\": 4 }";

        private const string LosingStages = "{ \"lives\": 0, \"items\": [], \"stages\": [ { \"id\": \"alley\", \"playerX\": 1, \"playerZ\": 1.5, \"sections\": [ "
            + "{ \"id\": \"end\", \"right\": 10, \"waves\": [ { \"enemies\": [ { \"enemy\": \"grunt\", \"x\": 2, \"z\": 1.5 }, "
            + "{ \"enemy\": \"boss\", \"x\": 9.5, \"z\": 1.5, \"boss\": true } ] } ] } ] } ] }";

        private const int MaxStepsToLose = 4000;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _warnings = new List<string>();
        private Bootstrap _bootstrap;
        private float _timeScale;
        private float _fixedDeltaTime;
        private IPauseState _pause;
        private VolumeSettings _volume;
        private ControlSettings _controls;

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
            _fixedDeltaTime = Time.fixedDeltaTime;
            _pause = TimeScaleArbiter.Pause;
            _volume = AppliedVolumeSettings.Current;
            _controls = AppliedControlSettings.Current;
            _warnings.Clear();

            _bootstrap = new GameObject("BrawlerBootstrapPlayTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var camera = new GameObject("BrawlerBootstrapPlayTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);

            // 画面・自動のポーズ・ボタンの絵柄は static な購読を残すので、この確かめに要る部品だけを用意させる。
            UseParts(KitHostParts.Sounds | KitHostParts.Feedback | KitHostParts.ScreenEffects | KitHostParts.Music | KitHostParts.PauseMenu);
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_bootstrap != null)
            {
                _bootstrap.ClosePause();
                if (_bootstrap.Stage != null)
                {
                    Object.DestroyImmediate(_bootstrap.Stage.gameObject);
                }

                _bootstrap.Controls?.Dispose();
            }

            for (var i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null)
                {
                    Object.DestroyImmediate(_made[i]);
                }
            }

            _made.Clear();
            TimeScaleArbiter.Pause = _pause;
            Time.timeScale = _timeScale;
            Time.fixedDeltaTime = _fixedDeltaTime;
            AppliedVolumeSettings.Apply(_volume);
            AppliedControlSettings.Apply(_controls);
        }

        [Test]
        public void AwakeHandsTheKitDataAndControlsToTheHost()
        {
            Call("Awake");

            var host = _bootstrap.Host;
            Assert.That(host, Is.SameAs(_bootstrap.GetComponent<KitHost>()));
            Assert.That(host.IsPrepared, Is.True);
            Assert.That(host.Options.KeyPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(host.Options.Parts & KitHostParts.HitStop, Is.EqualTo(KitHostParts.None));
            Assert.That(host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
            Assert.That(_bootstrap.Sounds.Spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(_bootstrap.Feedback.Spec.Find(SoundKeys.Won), Is.Not.Null);
            Assert.That(_bootstrap.Feedback.Sounds, Is.SameAs(_bootstrap.Sounds));
            Assert.That(_bootstrap.ScreenEffects, Is.SameAs(host.ScreenEffects), "the camera's screen effects are shared");
            var menu = _bootstrap.PauseMenu;
            Assert.That(menu.IsConfigured, Is.True);
            Assert.That(menu.Keys.Prefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(menu.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(menu.Spec.KeepEnabled, Has.Member(InputActions.PausePath));
            Assert.That(_bootstrap.IsPaused, Is.False);
        }

        [Test]
        public void TheHostReadsTheKitTouchLayoutAndShowsNothingWithoutATouchscreen()
        {
            UseParts(KitHostParts.TouchControls);
            var host = _bootstrap.gameObject.AddComponent<KitHost>();
            host.HasTouchscreen = () => false;

            Call("Awake");

            Assert.That(_bootstrap.Host, Is.SameAs(host), "a placed host is used");
            Assert.That(host.TouchControls, Is.Null);
            Assert.That(host.ResourceReader(TouchControlsJson.ResourcePath), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));
            Assert.That(host.ResourceReader(ButtonGlyphJson.ResourcePath), Is.SameAs(Resources.Load<TextAsset>(ButtonGlyphJson.ResourcePath)), "other files are read as before");
        }

        [Test]
        public void TheDefaultPartsLeaveTheHitStopToTheGame()
        {
            Assert.That(Bootstrap.DefaultHostParts & KitHostParts.HitStop, Is.EqualTo(KitHostParts.None));
            Assert.That(Bootstrap.DefaultHostParts & KitHostParts.SpeechDucking, Is.EqualTo(KitHostParts.None));
            foreach (var part in new[] { KitHostParts.Sounds, KitHostParts.Feedback, KitHostParts.Music, KitHostParts.PauseMenu, KitHostParts.PauseScreen, KitHostParts.TouchControls })
            {
                Assert.That(Bootstrap.DefaultHostParts & part, Is.EqualTo(part), part.ToString());
            }
        }

        [Test]
        public void EachCuePlaysItsOwnKeyWithoutWarningsWhenNoClipIsSet()
        {
            Call("Awake");
            Call("Start");
            var sounds = _bootstrap.Sounds;
            sounds.Clock = () => 10.0;
            Application.logMessageReceived += OnLog;

            foreach (var key in SoundKeys.All)
            {
                _bootstrap.Cue(key);

                Assert.That(sounds.LastPlay.Key, Is.EqualTo(key));
                Assert.That(sounds.LastPlay.Outcome, Is.Not.EqualTo(SoundOutcome.UnknownKey), key);
            }

            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void AnEventWithNoFeedbackRowStillPlaysItsSound()
        {
            Call("Awake");
            Call("Start");
            _bootstrap.Feedback.Use(new FeedbackSpec(new[] { new FeedbackEntry(SoundKeys.Won) }));
            var sounds = _bootstrap.Sounds;
            sounds.Clock = () => 10.0;

            _bootstrap.Cue(SoundKeys.Won);

            Assert.That(sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Won), "a feedback row without a sound leaves the sound to sounds.json");
        }

        [Test]
        public void TheMusicFollowsThePlay()
        {
            Call("Awake");
            Call("Start");

            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void WhilePausedTheGameDoesNotStepAndThePressesAreDropped()
        {
            Call("Awake");
            Call("Start");
            var step = StepSeconds();

            Assert.That(_bootstrap.Advance(new InputFrame(0f, 0f, attack: true), step * 0.01f), Is.Zero, "the press waits for the next step");
            Assert.That(_bootstrap.OpenPause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);
            var x = _bootstrap.Game.PlayerFighter.X;

            Assert.That(_bootstrap.Advance(new InputFrame(1f, 0f, attack: true), 1f), Is.Zero);
            Assert.That(_bootstrap.Game.PlayerFighter.X, Is.EqualTo(x));
            Assert.That(_bootstrap.Game.PlayerFighter.Move, Is.Null);

            Assert.That(_bootstrap.ClosePause(), Is.True);
            Assert.That(_bootstrap.Advance(InputFrame.None, step * 1.5f), Is.EqualTo(1));
            Assert.That(_bootstrap.Game.PlayerFighter.Move, Is.Null, "the press from before the pause is not carried past it");
        }

        [Test]
        public void WithoutAPauseAPressWaitsForTheNextStep()
        {
            Call("Awake");
            Call("Start");
            var step = StepSeconds();

            Assert.That(_bootstrap.Advance(new InputFrame(0f, 0f, attack: true), step * 0.01f), Is.Zero);
            Assert.That(_bootstrap.Advance(InputFrame.None, step * 1.5f), Is.EqualTo(1));

            Assert.That(_bootstrap.Game.PlayerFighter.Move, Is.Not.Null);
        }

        [Test]
        public void ARestartLeavesNoPauseOrStoppedTimeBehind()
        {
            Call("Awake");
            Call("Start");
            var timeScale = Time.timeScale;
            Assert.That(_bootstrap.OpenPause(), Is.True);

            _bootstrap.NewGame();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(timeScale));
            Assert.That(_bootstrap.Advance(InputFrame.None, StepSeconds() * 1.5f), Is.EqualTo(1));
        }

        [Test]
        public void StartPausesWhilePlayingAndOnlyRestartsAfterTheEnd()
        {
            Set("_tuning", Text("frail-tuning", FrailTuning));
            Set("_stages", Text("losing-stages", LosingStages));
            Call("Awake");
            Call("Start");
            Call("OnEnable");
            Call("Update");
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.True, "Start pauses while playing");

            var step = StepSeconds();
            for (var i = 0; i < MaxStepsToLose && !_bootstrap.Game.IsOver; i++)
            {
                _bootstrap.Advance(InputFrame.None, step);
            }

            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Defeat));
            Assert.That(_bootstrap.OpenPause(), Is.False, "no pause after the end");

            Call("Update");
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.False, "the host's Start does not open the pause after the end");
            Assert.That(_bootstrap.Controls.Restart.enabled, Is.True, "the same Start restarts");

            _bootstrap.NewGame();
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.False, "the Start that restarted does not also pause");
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match));

            Call("Update");
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.True);
            Assert.That(_bootstrap.OpenPause(), Is.True);
        }

        private float StepSeconds()
        {
            return 1f / _bootstrap.Content.Tuning.StepsPerSecond;
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log)
            {
                _warnings.Add(type + ": " + message);
            }
        }

        private void Call(string message)
        {
            typeof(Bootstrap)
                .GetMethod(message, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_bootstrap, null);
        }

        private void UseParts(KitHostParts parts)
        {
            var serialized = new SerializedObject(_bootstrap);
            serialized.FindProperty("_hostParts").intValue = (int)parts;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private void Set(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field + "._asset");
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

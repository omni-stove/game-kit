using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RailShooter.Tests
{
    // Edit Mode では AddComponent で Awake が走らないので、Prepare・PrepareControls・PrepareHost を順に呼んで流れを Frame で進める。
    // 本物の設定を読み書きしないよう、設定の保存先はテスト用の頭にし、Touchscreen の有無も渡す。
    public sealed class BootstrapHostTests
    {
        private const string _settingsPrefix = "RailShooter.Tests.BootstrapHost";

        private const string _shortPaths = "{ \"paths\": [ { \"id\": \"opening\", \"points\": [[0, 0, 0], [0, 0, 50]], \"speeds\": [25] } ] }";

        // ボスも敵もいない 2 秒の道筋。着けば勝つ。
        private const string _emptyStages = "{ \"stages\": [ { \"id\": \"quick\", \"pathId\": \"opening\", \"spawns\": [] } ] }";

        private const float _frame = 0.1f;

        private const int _maxFrames = 200;

        private static readonly InputFrame _rollTapped = new InputFrame(
            System.Numerics.Vector2.Zero, System.Numerics.Vector2.Zero, false, false, false, false, InputFrame.RollPress);

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _soundLogs = new List<string>();
        private Bootstrap _bootstrap;
        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();

            _bootstrap = new GameObject("RailShooterBootstrapHostTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var camera = new GameObject("RailShooterBootstrapHostTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            var host = _bootstrap != null ? _bootstrap.Host : null;
            if (host != null && host.PauseMenu != null)
            {
                host.PauseMenu.Close();
            }

            TimeScaleArbiter.CancelAll("test");

            // Edit Mode では Awake を通っていない物の OnDestroy が呼ばれないので、Play で Unity が呼ぶのと同じ口を直に呼ぶ。
            if (host != null)
            {
                Invoke(host, "OnDestroy");
            }

            if (_bootstrap != null)
            {
                Invoke(_bootstrap, "OnDestroy");
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            _soundLogs.Clear();
            DeleteSaved();
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void TheSettingsKeyPrefixIsTheKitName()
        {
            Assert.That(Bootstrap.SettingsKeyPrefix, Is.EqualTo("RailShooter"));
        }

        [Test]
        public void PreparingTheHostGivesTheKitSoundsFeedbackAndPause()
        {
            Prepare();

            var host = _bootstrap.Host;
            Assert.That(host, Is.SameAs(_bootstrap.GetComponent<KitHost>()));
            Assert.That(host.IsPrepared, Is.True);
            Assert.That(host.Options.KeyPrefix, Is.EqualTo(_settingsPrefix));
            Assert.That(host.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
            Assert.That(host.PauseMenu.Keys.Prefix, Is.EqualTo(_settingsPrefix));
            Assert.That(host.PauseMenu.Spec.KeepEnabled, Has.Member(Controls.MapName + "/" + Controls.PauseAction), "Pause closes what it opened");
            Assert.That(TimeScaleArbiter.Pause, Is.SameAs(host.PauseMenu));
            foreach (var key in SoundKeys.All)
            {
                Assert.That(host.Sounds.Spec.Find(key), Is.Not.Null, key);
            }

            foreach (var key in FeedbackKeys.All)
            {
                Assert.That(host.Feedback.Spec.Find(key), Is.Not.Null, key);
            }

            Assert.That(host.Feedback.Sounds, Is.SameAs(host.Sounds));
            Assert.That(() => _bootstrap.PrepareHost(_settingsPrefix, () => false), Throws.InvalidOperationException);
        }

        [Test]
        public void TheKitSoundsThinOutRepeatedEventsAndTheFeedbackPlaysTheSameSound()
        {
            var problems = new List<string>();

            var sounds = Bootstrap.LoadSounds(ResourcePaths.NewFiles(), problems);
            var feedback = Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var key in new[] { SoundKeys.Shot, SoundKeys.HomingShot, SoundKeys.Marked, SoundKeys.EnemyDown, SoundKeys.EnemyShot, SoundKeys.Deflected })
            {
                var entry = sounds.Find(key);
                Assert.That(entry.HasVoiceLimit, Is.True, key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f), key);
            }

            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(entry.Sound, Is.EqualTo(entry.Key), entry.Key);
            }

            Assert.That(feedback.Find(SoundKeys.Shot), Is.Null, "a repeated event has no rumble or hit stop");
        }

        [Test]
        public void TheHostNeedsTheControls()
        {
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);

            Assert.That(() => _bootstrap.PrepareHost(_settingsPrefix, () => false), Throws.InvalidOperationException);
            Assert.That(_bootstrap.GetComponent<KitHost>(), Is.Null);
        }

        [Test]
        public void ASetCatalogIsGivenToTheSoundPlayerAndTheMusic()
        {
            var sounds = Catalog();
            var music = ScriptableObject.CreateInstance<MusicCatalog>();
            _made.Add(music);
            _bootstrap.UseSounds(sounds);
            _bootstrap.UseMusic(music);

            Prepare();

            Assert.That(_bootstrap.Host.Sounds.Catalog, Is.SameAs(sounds));
            Assert.That(_bootstrap.Host.Music.Catalog, Is.SameAs(music));
        }

        [TestCase("OnTargetMarked", SoundKeys.Marked)]
        [TestCase("OnEnemyShotFired", SoundKeys.EnemyShot)]
        [TestCase("OnEnemyShotDeflected", SoundKeys.Deflected)]
        [TestCase("OnPlayerHit", SoundKeys.PlayerHit)]
        [TestCase("OnEnemyDestroyed", SoundKeys.EnemyDown)]
        [TestCase("OnChainDestroyed", SoundKeys.Chain)]
        [TestCase("OnRingPassed", SoundKeys.Ring)]
        [TestCase("OnBossAppeared", SoundKeys.BossAppeared)]
        [TestCase("OnBossPartDestroyed", SoundKeys.BossPartDown)]
        public void EachEventPlaysItsOwnKeyOnce(string handler, string key)
        {
            _bootstrap.UseSounds(Catalog());
            Prepare();

            Raise(handler);

            var sounds = _bootstrap.Host.Sounds;
            Assert.That(sounds.LastPlay.Key, Is.EqualTo(key));
            Assert.That(sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.Played));
            Assert.That(sounds.ActiveVoices, Is.EqualTo(1), "a big event is played by its feedback, not twice");
        }

        [TestCase(Outcome.Won, SoundKeys.Won, MusicCue.Victory)]
        [TestCase(Outcome.Lost, SoundKeys.Lost, MusicCue.Defeat)]
        public void TheOutcomePlaysItsKeyAndMusic(Outcome outcome, string key, MusicCue cue)
        {
            _bootstrap.UseSounds(Catalog());
            Prepare();
            Assert.That(_bootstrap.Host.Music.Cue, Is.EqualTo(MusicCue.Match), "a new game plays the music of the match");

            Invoke(_bootstrap, "OnDecided", outcome);

            Assert.That(_bootstrap.Host.Sounds.LastPlay.Key, Is.EqualTo(key));
            Assert.That(_bootstrap.Host.Sounds.ActiveVoices, Is.EqualTo(1));
            Assert.That(_bootstrap.Host.Music.Cue, Is.EqualTo(cue));
        }

        [Test]
        public void ShotKindsAndOutcomesPickTheirKeys()
        {
            Assert.That(SoundKeys.ForShot(ShotKind.Straight), Is.EqualTo(SoundKeys.Shot));
            Assert.That(SoundKeys.ForShot(ShotKind.Homing), Is.EqualTo(SoundKeys.HomingShot));
            Assert.That(SoundKeys.ForOutcome(Outcome.Won), Is.EqualTo(SoundKeys.Won));
            Assert.That(SoundKeys.ForOutcome(Outcome.Lost), Is.EqualTo(SoundKeys.Lost));
        }

        [Test]
        public void ShootingInAGamePlaysTheShot()
        {
            _bootstrap.UseSounds(Catalog());
            Prepare();

            Assert.That(_bootstrap.Frame(TestGames.Shoot, 1f / _bootstrap.View.StepsPerSecond), Is.EqualTo(1));

            Assert.That(_bootstrap.Host.Sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Shot));
            Assert.That(_bootstrap.Host.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.Played));
        }

        [Test]
        public void WithoutClipsAGameIsPlayedToTheEndWithoutWarnings()
        {
            Set("_paths", Text("short-paths", _shortPaths));
            Set("_stages", Text("empty-stages", _emptyStages));
            _bootstrap.UseSounds(Catalog(withClips: false));
            Prepare();
            Application.logMessageReceived += OnLog;

            _bootstrap.Frame(TestGames.Shoot, _frame);
            PlayToTheEnd();

            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(_bootstrap.Host.Sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Won));
            Assert.That(_bootstrap.Host.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip));
            Assert.That(_soundLogs, Is.Empty);
        }

        [Test]
        public void PauseOpensAndClosesWithoutAnyUi()
        {
            Prepare();
            _bootstrap.Controls.Enable();

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(PauseState.FrozenTimeScale));
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.True, "Pause stays on to close the menu again");
            Assert.That(_bootstrap.Controls.Shot.enabled, Is.False);

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            Assert.That(_bootstrap.Controls.Shot.enabled, Is.True);
        }

        [Test]
        public void NoStepIsTakenWhilePaused()
        {
            Prepare();
            Assert.That(_bootstrap.Frame(InputFrame.None, _frame), Is.GreaterThan(0));
            _bootstrap.TogglePause();
            var seconds = _bootstrap.Game.Seconds;
            var distance = _bootstrap.Game.Runner.Distance;

            for (var i = 0; i < 10; i++)
            {
                Assert.That(_bootstrap.Frame(TestGames.Shoot, _frame), Is.Zero);
            }

            Assert.That(_bootstrap.Game.Seconds, Is.EqualTo(seconds));
            Assert.That(_bootstrap.Game.Runner.Distance, Is.EqualTo(distance));
            Assert.That(_bootstrap.Game.Shots, Is.Empty);

            _bootstrap.TogglePause();

            Assert.That(_bootstrap.Frame(InputFrame.None, _frame), Is.GreaterThan(0));
            Assert.That(_bootstrap.Game.Seconds, Is.GreaterThan(seconds));
        }

        [Test]
        public void ARollPressedBeforePausingIsNotCarriedPastIt()
        {
            Prepare();

            // 刻みの進まないフレームの押下は、次に進む刻みまで預けられる。
            Assert.That(_bootstrap.Frame(_rollTapped, 0f), Is.Zero);
            _bootstrap.TogglePause();
            _bootstrap.TogglePause();

            Assert.That(_bootstrap.Frame(InputFrame.None, 1f / _bootstrap.View.StepsPerSecond), Is.EqualTo(1));
            Assert.That(_bootstrap.Game.IsRolling, Is.False);
        }

        [Test]
        public void ANewGameClosesThePauseAndDropsTheHitStop()
        {
            Prepare();
            Assert.That(_bootstrap.Host.Feedback.Play(FeedbackKeys.PlayerHit), Is.True);
            Assert.That(_bootstrap.Host.Feedback.HitStopRemainingSeconds, Is.GreaterThan(0f), "the shipped hit of the player stops the time a little");
            _bootstrap.TogglePause();

            _bootstrap.NewGame();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            Assert.That(_bootstrap.Host.Feedback.HitStopRemainingSeconds, Is.Zero);
            Assert.That(_bootstrap.Host.Feedback.ActivePulses, Is.Zero);
            Assert.That(_bootstrap.Host.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void AfterTheEndOnlyRestartWorksAndPauseComesBackWithTheNextGame()
        {
            Set("_paths", Text("short-paths", _shortPaths));
            Set("_stages", Text("empty-stages", _emptyStages));
            Prepare();
            _bootstrap.Controls.Enable();
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.True);

            PlayToTheEnd();

            Assert.That(_bootstrap.Controls.Pause.enabled, Is.False, "the Start button only restarts after the end");
            Assert.That(_bootstrap.Controls.Restart.enabled, Is.True);
            Assert.That(_bootstrap.TogglePause(), Is.False);
            Assert.That(_bootstrap.IsPaused, Is.False);

            _bootstrap.NewGame();
            Invoke(_bootstrap, "Update");

            Assert.That(_bootstrap.Controls.Pause.enabled, Is.True);
            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);
        }

        [Test]
        public void TheKitTouchControlsAreLaidOutOnATouchscreen()
        {
            Prepare(hasTouchscreen: true);

            var touch = _bootstrap.Host.TouchControls;
            Assert.That(touch, Is.Not.Null);
            var sticks = touch.GetComponentsInChildren<TouchStick>(true);
            var buttons = touch.GetComponentsInChildren<TouchButton>(true);
            Assert.That(sticks.Select(s => s.ControlId), Is.EqualTo(new[] { "move", "aim" }));
            Assert.That(buttons.Select(b => b.ControlId), Is.EqualTo(new[] { "shot", "roll", "boost", "brake", "pause" }));
            Assert.That(sticks.Concat<OnScreenTouchControl>(buttons).Select(c => c.Actions), Has.All.SameAs(_bootstrap.Controls.Actions));
        }

        [Test]
        public void NoTouchControlsAreShownWithoutATouchscreen()
        {
            Prepare();

            Assert.That(_bootstrap.Host.TouchControls, Is.Null);
            Assert.That(Object.FindAnyObjectByType<OnScreenTouchControl>(), Is.Null);
        }

        [Test]
        public void TheKitTouchControlsNameOnlyKitActions()
        {
            var spec = TouchControlsJson.Parse(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath).text, ResourcePaths.TouchControlsPath);

            var actions = spec.Sticks.Select(s => s.Action).Concat(spec.Buttons.Select(b => b.Action)).ToArray();

            Assert.That(actions, Is.SubsetOf(Controls.ActionNames));
            Assert.That(actions, Has.Member(Controls.PauseAction), "a touchscreen has no Escape or Start to pause with");
        }

        private static void Invoke(object target, string method, params object[] args)
        {
            var info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, method);
            info.Invoke(target, args.Length == 0 ? null : args);
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(_settingsPrefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
            PlayerPrefs.Save();
        }

        // 引数の中身を使わない出来事なので、既定の値で呼ぶ。
        private void Raise(string handler)
        {
            var info = typeof(Bootstrap).GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, handler);
            var args = info.GetParameters().Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
            info.Invoke(_bootstrap, args);
        }

        private void Prepare(bool hasTouchscreen = false)
        {
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            Assert.That(_bootstrap.PrepareControls(), Is.True);
            _bootstrap.PrepareHost(_settingsPrefix, () => hasTouchscreen);
            _bootstrap.NewGame();
        }

        private void PlayToTheEnd()
        {
            for (var i = 0; i < _maxFrames && !_bootstrap.Game.IsOver; i++)
            {
                _bootstrap.Frame(InputFrame.None, _frame);
            }

            Assert.That(_bootstrap.Game.IsOver, Is.True);
        }

        private SoundCatalog Catalog(bool withClips = true)
        {
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(catalog);
            if (withClips)
            {
                var entries = new List<LookEntry<AudioClip>>();
                foreach (var key in SoundKeys.All)
                {
                    var clip = AudioClip.Create(key, 4410, 1, 44100, false);
                    _made.Add(clip);
                    entries.Add(new LookEntry<AudioClip>(key, clip));
                }

                catalog.Clips = entries;
            }

            return catalog;
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log && (message.StartsWith(SoundPlayer.LogTag, StringComparison.Ordinal) || message.StartsWith(FeedbackPlayer.LogTag, StringComparison.Ordinal)))
            {
                _soundLogs.Add(message);
            }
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

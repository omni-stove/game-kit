using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    // 手触り・効果音・曲・ポーズ・タッチ操作を Bootstrap の流れごと確かめる。Edit Mode では Unity が Awake・Start・Update を呼ばないので、
    // Play と同じ順に手で呼び、入力は機器の代わりに Advance へ渡す。
    public sealed class BootstrapPlayTests
    {
        // 自機の目の前で動かない的を 1 体だけ置き、1 振りで当たって倒れないようにする。敵の振りや撃破の手触りを混ぜないため。
        private const string StillBehaviors = "{ \"trees\": [ { \"id\": \"still\", \"root\": { \"type\": \"Action\", \"key\": \"hold\" } } ] }";

        private const string TargetEnemies = "{ \"enemies\": [ { \"id\": \"target\", \"behaviorId\": \"still\", \"nameKey\": \"topdown.enemy.target\", "
            + "\"visualId\": \"enemy.target\", \"maxHealth\": 1000, \"attack\": { \"range\": 1, \"arcDegrees\": 90, \"damage\": 1, "
            + "\"windupSeconds\": 0.2, \"cooldownSeconds\": 1 } } ] }";

        private const string TargetRoom = "{ \"playerSpawn\": [0, -5], \"rooms\": [ { \"id\": \"only\", \"width\": 14, \"length\": 14, "
            + "\"enemies\": [ { \"kind\": \"target\", \"position\": [0, -3.5] } ] } ] }";

        private const string HeavyAttackHit = "{ \"feedbacks\": [ { \"key\": \"attackHit\", \"hitStop\": \"heavy\" } ] }";

        private const int MaxSteps = 100;

        private static readonly InputFrame _swing = new InputFrame(System.Numerics.Vector2.Zero, false, true);
        private static readonly InputFrame _swingAndDodge = new InputFrame(new System.Numerics.Vector2(1f, 0f), true, true);

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            Time.timeScale = 1f;
            CallArbiter("ResetState");
            _bootstrap = new GameObject("TopDownBootstrapPlayTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null && _bootstrap.Controls != null)
            {
                Call("OnDestroy");
            }

            if (_bootstrap != null)
            {
                HostCleanup.Release(_bootstrap.Host);
            }

            if (_bootstrap != null && _bootstrap.Stage != null)
            {
                Object.DestroyImmediate(_bootstrap.Stage.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            CallArbiter("ResetState");
            TimeScaleArbiter.Pause = null;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
        }

        [Test]
        public void TheKitFeedbackJsonReadsWithoutProblemsAndMatchesTheBuiltInRows()
        {
            var problems = new List<string>();

            var spec = Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec, Is.Not.SameAs(Feedbacks.Default), "the file was read, not replaced by the defaults");
            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EqualTo(Feedbacks.Keys));
            foreach (var key in Feedbacks.Keys)
            {
                var read = spec.Find(key);
                var builtIn = Feedbacks.Default.Find(key);
                Assert.That(read.HitStop, Is.EqualTo(builtIn.HitStop), key);
                Assert.That(read.Rumble, Is.EqualTo(builtIn.Rumble), key);
                Assert.That(read.Sound, Is.EqualTo(builtIn.Sound), key);
                Assert.That(read.HasScreenEffect, Is.False, key + ": the kit leaves screen effects to the game");
                if (read.HasHitStop)
                {
                    Assert.That(HitStopSpec.Default.Find(read.HitStop), Is.Not.Null, key + " names a built-in hit stop strength");
                }
            }

            Assert.That(spec.Find(Feedbacks.AttackHit).HitStop, Is.EqualTo(HitStopSpec.LightId));
            Assert.That(spec.Find(Feedbacks.EnemyKilled).HitStop, Is.EqualTo(HitStopSpec.MediumId));
            Assert.That(spec.Find(Feedbacks.Dodged).HasHitStop, Is.False);
        }

        [Test]
        public void ASetFeedbackIsReadInsteadOfResources()
        {
            Set("_feedback", Text("custom-feedback", HeavyAttackHit));
            var problems = new List<string>();

            var spec = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(_bootstrap.Files[ResourcePaths.FeedbackFile].name, Is.EqualTo("custom-feedback"));
            Assert.That(spec.Find(Feedbacks.AttackHit).HitStop, Is.EqualTo(HitStopSpec.HeavyId));
            Assert.That(spec.Find(Feedbacks.Won), Is.Null, "the rows are not mixed with the kit file");
        }

        [Test]
        public void AFeedbackThatCannotBeReadIsReportedAndFallsBackToTheBuiltInRows()
        {
            Set("_feedback", Text("broken-feedback", "{ \"feedbacks\": [ { \"key\": \"attackHit\", \"rumble\": { \"low\": 0.5 } } ] }"));
            var problems = new List<string>();

            var spec = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(spec, Is.SameAs(Feedbacks.Default));
        }

        [Test]
        public void AnAttackThatHitsSlowsTimeAsTheFeedbackRowSaysAndThenRestoresIt()
        {
            StartGame();
            var row = _bootstrap.FeedbackSpec.Find(Feedbacks.AttackHit);
            Assert.That(row.HitStop, Is.EqualTo(HitStopSpec.LightId), "Resources/TopDown/feedback.json");
            var hitStop = _bootstrap.Feedback.HitStopSpec;
            var strength = hitStop.Find(row.HitStop);
            Assert.That(strength, Is.Not.Null);

            HitTheTarget();

            var request = TimeScaleArbiter.Requests.Single(r => r.Reason == hitStop.Reason);
            Assert.That(request.Scale, Is.EqualTo(strength.Scale));
            Assert.That(request.RemainingSeconds, Is.EqualTo(strength.Seconds));

            TickArbiter(0f);
            Assert.That(Time.timeScale, Is.EqualTo(strength.Scale).Within(1e-5f), "time slows down as soon as the hit lands");

            TickArbiter(strength.Seconds * 0.5f);
            Assert.That(Time.timeScale, Is.EqualTo(strength.Scale).Within(1e-5f), "time stays slow for the row's seconds");

            TickArbiter(strength.Seconds);
            Assert.That(Time.timeScale, Is.EqualTo(1f).Within(1e-5f), "time comes back after the row's seconds");
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void ThePauseStopsTheKitInputButPauseAndOpensWithNoScreen()
        {
            StartGame();
            var controls = _bootstrap.Controls;
            controls.Enable();

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(controls.Pause.enabled, Is.True, "the pause can be closed by pressing Pause again");
            Assert.That(controls.Attack.enabled, Is.False);
            Assert.That(controls.Dodge.enabled, Is.False);
            Assert.That(controls.Move.enabled, Is.False);
            Assert.That(controls.Restart.enabled, Is.False);
            Assert.That(Time.timeScale, Is.Zero, "the settings menu freezes time by default");
            Assert.That(TimeScaleArbiter.IsPaused, Is.True, "hit stops and rumble wait while the pause is open");

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(controls.Attack.enabled, Is.True);
            Assert.That(controls.Dodge.enabled, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void TheSettingsAreSavedUnderTheKitName()
        {
            StartGame();

            Assert.That(_bootstrap.Settings.IsConfigured, Is.True);
            Assert.That(_bootstrap.Settings.Keys.Prefix, Is.EqualTo("TopDown"));
            Assert.That(_bootstrap.Settings.Keys.Volume, Is.EqualTo("TopDown." + SettingsMenuKeys.VolumeName));
            Assert.That(_bootstrap.Settings.Keys.Bindings, Is.EqualTo("TopDown." + SettingsMenuKeys.BindingsName));
            Assert.That(_bootstrap.Settings.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(_bootstrap.Settings.Spec.KeepEnabled, Has.Member(Controls.PausePath));
            Assert.That(_bootstrap.Host.Options.KeyPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(_bootstrap.Host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
        }

        [Test]
        public void TheHostWiresTheFeedbackToTheSoundPlayerAndTheKitRows()
        {
            StartGame();

            Assert.That(_bootstrap.Host, Is.SameAs(_bootstrap.GetComponent<KitHost>()));
            Assert.That(_bootstrap.Feedback, Is.SameAs(_bootstrap.Host.Feedback));
            Assert.That(_bootstrap.Feedback.Sounds, Is.SameAs(_bootstrap.Sounds), "one call plays the rumble and the sound of an event");
            Assert.That(_bootstrap.Feedback.Spec, Is.SameAs(_bootstrap.FeedbackSpec));
            Assert.That(_bootstrap.Sounds.Spec, Is.SameAs(_bootstrap.SoundSpec));
            Assert.That(_bootstrap.SoundSpec.Sounds.Select(s => s.Key), Is.EqualTo(SoundKeys.Keys), "Resources/TopDown/sounds.json");
        }

        [Test]
        public void TheKitSoundsJsonReadsWithoutProblemsAndMatchesTheBuiltInRows()
        {
            var problems = new List<string>();

            var spec = Bootstrap.LoadSounds(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec, Is.Not.SameAs(SoundKeys.Default), "the file was read, not replaced by the defaults");
            Assert.That(spec.MaxVoices, Is.EqualTo(SoundKeys.Default.MaxVoices));
            Assert.That(spec.Sounds.Select(s => s.Key), Is.EqualTo(SoundKeys.Keys));
            foreach (var key in SoundKeys.Keys)
            {
                var read = spec.Find(key);
                var builtIn = SoundKeys.Default.Find(key);
                Assert.That(read.Clips, Is.EqualTo(new[] { key }), key + " plays the catalog clip with the key as its id");
                Assert.That(read.Volume, Is.EqualTo(builtIn.Volume), key);
                Assert.That(read.VolumeJitter, Is.EqualTo(builtIn.VolumeJitter), key);
                Assert.That(read.PitchJitter, Is.EqualTo(builtIn.PitchJitter), key);
                Assert.That(read.MaxVoices, Is.EqualTo(builtIn.MaxVoices), key);
                Assert.That(read.MinIntervalSeconds, Is.EqualTo(builtIn.MinIntervalSeconds), key);
                Assert.That(read.Priority, Is.EqualTo(builtIn.Priority), key);
            }

            foreach (var repeated in new[] { SoundKeys.Swing, SoundKeys.EnemyHit, SoundKeys.EnemyWindup, SoundKeys.PlayerHurt })
            {
                Assert.That(spec.Find(repeated).MinIntervalSeconds, Is.GreaterThan(0f), repeated + " is thinned out");
                Assert.That(spec.Find(repeated).MaxVoices, Is.GreaterThan(0), repeated + " has a voice limit");
            }
        }

        [Test]
        public void EverySoundTheFeedbackPlaysIsARowOfTheSoundsJson()
        {
            var feedback = Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), new List<string>());
            var sounds = Bootstrap.LoadSounds(ResourcePaths.NewFiles(), new List<string>());

            foreach (var entry in feedback.Feedbacks.Concat(Feedbacks.Default.Feedbacks).Where(f => f.HasSound))
            {
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
                Assert.That(SoundKeys.Default.Find(entry.Sound), Is.Not.Null, entry.Key);
            }
        }

        [Test]
        public void ASetSoundsFileIsReadInsteadOfResources()
        {
            Set("_sounds", Text("custom-sounds", "{ \"sounds\": [ { \"key\": \"swing\", \"volume\": 0.25 } ] }"));
            var problems = new List<string>();

            var spec = _bootstrap.ReadSounds(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec.Find(SoundKeys.Swing).Volume, Is.EqualTo(0.25f));
            Assert.That(spec.Find(SoundKeys.Won), Is.Null, "the rows are not mixed with the kit file");
        }

        [Test]
        public void ASoundsFileThatCannotBeReadIsReportedAndFallsBackToTheBuiltInRows()
        {
            Set("_sounds", Text("broken-sounds", "{ \"sounds\": [ { \"key\": \"swing\", \"volume\": 3 } ] }"));
            var problems = new List<string>();

            var spec = _bootstrap.ReadSounds(problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(spec, Is.SameAs(SoundKeys.Default));
        }

        // 音と手触りのある出来事は feedback.json の行の sound から、手触りの無い出来事は直に鳴る。どちらも同じ SoundPlayer に届く。
        [TestCase("OnPlayerAttacked", SoundKeys.Swing, Outcome.None)]
        [TestCase("OnPlayerDodged", SoundKeys.Dodge, Outcome.None)]
        [TestCase("OnPlayerHurt", SoundKeys.PlayerHurt, Outcome.None)]
        [TestCase("OnEnemyAttacked", SoundKeys.EnemyWindup, Outcome.None)]
        [TestCase("OnEnemyHurt", SoundKeys.EnemyHit, Outcome.None)]
        [TestCase("OnEnemyKilled", SoundKeys.EnemyDown, Outcome.None)]
        [TestCase("OnRoomCleared", SoundKeys.RoomCleared, Outcome.None)]
        [TestCase("OnEnded", SoundKeys.Won, Outcome.Won)]
        [TestCase("OnEnded", SoundKeys.Lost, Outcome.Died)]
        [TestCase("OnEnded", SoundKeys.Lost, Outcome.TimeUp)]
        public void EachEventPlaysItsSoundKey(string handler, string key, Outcome outcome)
        {
            StartGame();
            _bootstrap.Sounds.Catalog = Catalog(SoundKeys.Keys);

            Raise(handler, outcome);

            var play = _bootstrap.Sounds.LastPlay;
            Assert.That(play.Key, Is.EqualTo(key));
            Assert.That(play.Outcome, Is.EqualTo(SoundOutcome.Played));
            Assert.That(play.ClipId, Is.EqualTo(key), "the catalog clip has the key as its id");
        }

        [Test]
        public void TheDoorOpeningRumblesWithoutASound()
        {
            StartGame();
            _bootstrap.Sounds.Catalog = Catalog(SoundKeys.Keys);

            Raise("OnDoorOpened", Outcome.None);

            Assert.That(_bootstrap.Sounds.LastPlay.Key, Is.Null, "nothing was played");
            Assert.That(_bootstrap.FeedbackSpec.Find(Feedbacks.DoorOpened).HasRumble, Is.True);
        }

        [Test]
        public void WithNoClipsEveryEventGoesOnSilentlyAsAKnownKey()
        {
            StartGame();
            _bootstrap.Sounds.Catalog = Catalog(new string[0]);

            foreach (var handler in new[] { "OnPlayerAttacked", "OnPlayerDodged", "OnPlayerHurt", "OnEnemyAttacked", "OnEnemyHurt", "OnEnemyKilled", "OnRoomCleared", "OnEnded" })
            {
                Raise(handler, Outcome.Won);

                Assert.That(_bootstrap.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip), handler + " names a key of sounds.json, so no warning is logged");
            }

            Assert.That(_bootstrap.Sounds.ActiveVoices, Is.Zero);
        }

        [Test]
        public void ASoundCatalogSetOnTheBootstrapIsGivenToTheSoundPlayer()
        {
            var catalog = Catalog(SoundKeys.Keys);
            SetReference("_soundCatalog", catalog);

            StartGame();

            Assert.That(_bootstrap.SoundCatalog, Is.SameAs(catalog));
            Assert.That(_bootstrap.Sounds.Catalog, Is.SameAs(catalog));
        }

        [Test]
        public void TheMusicFollowsThePlayAndTheOutcome()
        {
            var catalog = ScriptableObject.CreateInstance<MusicCatalog>();
            _made.Add(catalog);
            SetReference("_musicCatalog", catalog);

            StartGame();

            Assert.That(_bootstrap.Music, Is.SameAs(_bootstrap.Host.Music));
            Assert.That(_bootstrap.Music.Catalog, Is.SameAs(catalog));
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match), "the match music plays while playing");

            Raise("OnEnded", Outcome.Won);
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Victory));

            _bootstrap.NewGame();
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match), "a restart goes back to the match music");

            Raise("OnEnded", Outcome.TimeUp);
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Defeat));
            Assert.That(_bootstrap.Music.TargetClip, Is.Null, "an empty catalog stays silent");
        }

        [TestCase(Outcome.None, MusicCue.Match)]
        [TestCase(Outcome.Won, MusicCue.Victory)]
        [TestCase(Outcome.Died, MusicCue.Defeat)]
        [TestCase(Outcome.TimeUp, MusicCue.Defeat)]
        public void EachOutcomeHasItsMusicCue(Outcome outcome, MusicCue cue)
        {
            Assert.That(MusicCues.For(outcome), Is.EqualTo(cue));
        }

        [Test]
        public void WithATouchscreenTheHostLaysOutTheKitTouchControls()
        {
            var host = _bootstrap.gameObject.AddComponent<KitHost>();
            host.HasTouchscreen = () => true;

            StartGame();

            var root = _bootstrap.Host.TouchControls;
            Assert.That(root, Is.Not.Null);
            var ids = root.GetComponentsInChildren<OnScreenTouchControl>(true).Select(c => c.ControlId).ToArray();
            var spec = TouchControlsJson.Parse(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath).text, ResourcePaths.TouchControlsPath);
            Assert.That(ids, Is.EqualTo(spec.Sticks.Select(s => s.Id).Concat(spec.Buttons.Select(b => b.Id))), "Resources/TopDown/touch-controls.json");
            foreach (var action in spec.Sticks.Select(s => s.Action).Concat(spec.Buttons.Select(b => b.Action)))
            {
                Assert.That(Controls.ActionNames, Has.Member(action), "each touch control drives a kit action");
            }
        }

        [Test]
        public void WithoutATouchscreenNoTouchControlsAreShown()
        {
            var host = _bootstrap.gameObject.AddComponent<KitHost>();
            host.HasTouchscreen = () => false;

            StartGame();

            Assert.That(_bootstrap.Host.TouchControls, Is.Null);
        }

        [Test]
        public void TheHostReadsTheTouchControlsFromTheSlotThenTheKitFolder()
        {
            var slot = Text("custom-touch", "{}");
            var kit = Text("kit-touch", "{}");
            var other = Text("other", "{}");
            var asked = new List<string>();
            System.Func<string, TextAsset> fromResources = path =>
            {
                asked.Add(path);
                return path == ResourcePaths.TouchControlsPath ? kit : path == "Tuning/button-glyphs" ? other : null;
            };

            Assert.That(Bootstrap.ReadHostResource(TouchControlsJson.ResourcePath, slot, fromResources), Is.SameAs(slot));
            Assert.That(asked, Is.Empty, "a set slot is used without looking in Resources");
            Assert.That(Bootstrap.ReadHostResource(TouchControlsJson.ResourcePath, null, fromResources), Is.SameAs(kit));
            Assert.That(Bootstrap.ReadHostResource("Tuning/button-glyphs", null, fromResources), Is.SameAs(other), "other files are read as they are");
            Assert.That(Bootstrap.ReadHostResource(TouchControlsJson.ResourcePath, null, _ => null), Is.Null);
            Assert.Throws<System.ArgumentNullException>(() => Bootstrap.ReadHostResource(TouchControlsJson.ResourcePath, null, null));
        }

        [Test]
        public void NoStepRunsWhilePausedAndThePressesAroundThePauseNeitherAttackNorDodge()
        {
            StartGame();
            var game = _bootstrap.Game;
            var step = 1.0 / _bootstrap.Content.Spec.StepsPerSecond;
            var attacks = 0;
            var dodges = 0;
            game.PlayerAttacked += () => attacks++;
            game.PlayerDodged += () => dodges++;

            Assert.That(_bootstrap.Advance(_swingAndDodge, 0.0), Is.Zero, "this press waits for the next step");
            _bootstrap.TogglePause();
            var elapsed = game.ElapsedSeconds;

            Assert.That(_bootstrap.Advance(_swingAndDodge, 1.0), Is.Zero);
            Assert.That(game.ElapsedSeconds, Is.EqualTo(elapsed), "no step runs while paused");

            _bootstrap.TogglePause();
            Assert.That(_bootstrap.Advance(_swingAndDodge, step), Is.EqualTo(1), "the frame that closed the pause steps");
            Assert.That(_bootstrap.Advance(InputFrame.None, step), Is.EqualTo(1));

            Assert.That(game.ElapsedSeconds, Is.GreaterThan(elapsed));
            Assert.That(attacks, Is.Zero, "neither the press that closed the pause nor the one before it attacks");
            Assert.That(dodges, Is.Zero, "neither the press that closed the pause nor the one before it dodges");

            _bootstrap.Advance(_swing, step);
            Assert.That(attacks, Is.EqualTo(1), "a press after the pause attacks");
        }

        [Test]
        public void ARestartLeavesNoHitStopRumbleOrPauseBehind()
        {
            StartGame();
            HitTheTarget();
            TickArbiter(0f);
            _bootstrap.TogglePause();
            var first = _bootstrap.Game;

            _bootstrap.NewGame();

            Assert.That(_bootstrap.Game, Is.Not.SameAs(first));
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(TimeScaleArbiter.IsPaused, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_bootstrap.Feedback.ActivePulses, Is.Zero);
            TickArbiter(0f);
            Assert.That(Time.timeScale, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void DestroyingTheBootstrapLeavesNoHitStopRumbleOrPauseBehind()
        {
            StartGame();
            HitTheTarget();
            TickArbiter(0f);
            _bootstrap.TogglePause();
            var settings = _bootstrap.Settings;

            Call("OnDestroy");
            Assert.That(settings.IsOpen, Is.False, "the pause is closed before the input actions are disposed");
            HostCleanup.Release(_bootstrap.Host);

            Assert.That(settings.IsOpen, Is.False);
            Assert.That(TimeScaleArbiter.Pause, Is.Null);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_bootstrap.Feedback.ActivePulses, Is.Zero);
            TickArbiter(0f);
            Assert.That(Time.timeScale, Is.EqualTo(1f).Within(1e-5f));
        }

        // TimeScaleArbiter の Update は Edit Mode で走らず、刻みを進める入り口は core のテストにだけ開いているので、リフレクションで呼ぶ。
        private static void TickArbiter(float realDeltaSeconds)
        {
            typeof(TimeScaleArbiter).GetMethod("Tick", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { realDeltaSeconds, TimeScaleArbiter.IsPaused });
        }

        private static void CallArbiter(string method)
        {
            typeof(TimeScaleArbiter).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        }

        private void StartGame()
        {
            Set("_behaviors", Text("still-behaviors", StillBehaviors));
            Set("_enemies", Text("target-enemies", TargetEnemies));
            Set("_rooms", Text("target-room", TargetRoom));
            var camera = new GameObject("TopDownBootstrapPlayTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, camera);
            Call("Awake");
            Call("Start");
            Assert.That(_bootstrap.IsReady, Is.True);
            Assert.That(_bootstrap.Game.Enemies, Has.Count.EqualTo(1));
        }

        private void HitTheTarget()
        {
            var step = 1.0 / _bootstrap.Content.Spec.StepsPerSecond;
            var hits = 0;
            _bootstrap.Game.EnemyHurt += (enemy, damage) => hits++;

            _bootstrap.Advance(_swing, step);
            for (var i = 0; i < MaxSteps && hits == 0; i++)
            {
                _bootstrap.Advance(InputFrame.None, step);
            }

            Assert.That(hits, Is.EqualTo(1), "the swing reaches the target in front");
            Assert.That(_bootstrap.Game.Enemies[0].IsDead, Is.False);
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private SoundCatalog Catalog(IEnumerable<string> ids)
        {
            var entries = new List<LookEntry<AudioClip>>();
            foreach (var id in ids)
            {
                var clip = AudioClip.Create(id, 4410, 1, 44100, false);
                _made.Add(clip);
                entries.Add(new LookEntry<AudioClip>(id, clip));
            }

            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            catalog.Clips = entries;
            _made.Add(catalog);
            return catalog;
        }

        // Game のイベントは進行の中でしか起きず、勝ち負けまで通すと長くなるので、Bootstrap がイベントを受ける口を直に呼ぶ。
        private void Raise(string handler, Outcome outcome)
        {
            var method = typeof(Bootstrap).GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, handler);
            var args = method.GetParameters().Select(p =>
            {
                if (p.ParameterType == typeof(Enemy))
                {
                    return (object)_bootstrap.Game.Enemies[0];
                }

                if (p.ParameterType == typeof(Outcome))
                {
                    return outcome;
                }

                return 0;
            }).ToArray();
            method.Invoke(_bootstrap, args);
        }

        private void Call(string method)
        {
            typeof(Bootstrap).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_bootstrap, null);
        }

        private void SetReference(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field);
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Action3D.Core;
using Action3D.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Action3D.Tests
{
    // Edit Mode では Awake・Start・Update が走らないので、Play での順に呼び、1 フレームは Advance に入力を渡して進める。
    public sealed class BootstrapFeelTests
    {
        // 床の上の (0, 0, 5) に動かない歩く敵を 1 体置いたハブ。
        private const string StompStages = "{ \"hub\": \"only\", \"stages\": [ { \"id\": \"only\", \"start\": [0, 0, 0], "
            + "\"blocks\": [ { \"min\": [-10, -1, -10], \"max\": [10, 0, 10] } ], \"stars\": [ { \"id\": \"only.star\", \"at\": [8, 1, -8] } ], "
            + "\"enemies\": [ { \"id\": \"only.walker\", \"kind\": \"walker\", \"at\": [0, 0, 5] } ] } ] }";

        private const float LookSeconds = 0.05f;

        private readonly List<Object> _made = new List<Object>();
        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private IPauseState _pauseBefore;
        private Func<bool> _networkSessionBefore;
        private bool _dedicatedServerBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private Bootstrap _bootstrap;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _pauseBefore = TimeScaleArbiter.Pause;
            _networkSessionBefore = TimeScaleArbiter.NetworkSessionSource;
            _dedicatedServerBefore = TimeScaleArbiter.IsDedicatedServer;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Arbiter("ResetState");
            TimeScaleArbiter.NetworkSessionSource = null;
            TimeScaleArbiter.IsDedicatedServer = false;

            var camera = new GameObject("Action3DFeelTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap = new GameObject("Action3DFeelTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var stages = new TextAsset(StompStages) { name = "stomp-stages" };
            _made.Add(stages);
            var serialized = new SerializedObject(_bootstrap);
            serialized.FindProperty("_stages._asset").objectReferenceValue = stages;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _bootstrap.Wire(camera);
            _bootstrap.UseSaves(new EmptyStorage());
            _bootstrap.UseSoundCatalog(Catalog());

            // 既定の Resources 読み込みに落ちると、他のキットの scene-transition.json を拾って SceneTransitionRunner を作ってしまう。
            var kitHost = _bootstrap.gameObject.AddComponent<KitHost>();
            kitHost.ResourceReader = _ => null;
            kitHost.HasTouchscreen = () => false;

            Call("Awake");
            Call("Start");

            // 鳴った音が鳴り終わらないよう、音の時計をテストが進める。
            _now = 0.0;
            _bootstrap.Sounds.Clock = () => _now;

            // 保存された設定に頼らないよう、Awake が読んだ設定を既定へ戻す。
            AppliedControlSettings.Apply(ControlSettings.Default);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null)
            {
                if (_bootstrap.Settings != null)
                {
                    _bootstrap.Settings.Close();
                }

                _bootstrap.Controls?.Dispose();
                if (_bootstrap.View != null)
                {
                    Object.DestroyImmediate(_bootstrap.View.gameObject);
                }

                if (_bootstrap.Host != null)
                {
                    Release(_bootstrap.Host);
                }
            }

            foreach (var runner in Object.FindObjectsByType<SceneTransitionRunner>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(runner.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            Arbiter("ResetState");
            TimeScaleArbiter.Pause = _pauseBefore;
            TimeScaleArbiter.NetworkSessionSource = _networkSessionBefore;
            TimeScaleArbiter.IsDedicatedServer = _dedicatedServerBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
        }

        [Test]
        public void StompingAnEnemySlowsTimeByTheFeedbackRowAndThenPutsItBack()
        {
            var row = _bootstrap.FeedbackSpec.Find(FeedbackKeys.EnemyStomped);
            Assert.That(row, Is.Not.Null, "feedback.json has a row for stomping an enemy");
            Assert.That(row.HasHitStop, Is.True);
            var strength = _bootstrap.Feedback.HitStopSpec.Find(row.HitStop);
            Assert.That(strength, Is.Not.Null, row.HitStop);

            Stomp();

            var request = TimeScaleArbiter.Requests.Single(r => r.Reason == _bootstrap.Feedback.HitStopSpec.Reason);
            Assert.That(request.Scale, Is.EqualTo(strength.Scale));
            Assert.That(request.RemainingSeconds, Is.EqualTo(strength.Seconds));

            Arbiter("Tick", 0f, false);
            Assert.That(Time.timeScale, Is.EqualTo(strength.Scale).Within(1e-6f), "slowed while the hit stop lasts");

            Arbiter("Tick", strength.Seconds, false);
            Assert.That(Time.timeScale, Is.EqualTo(1f), "back to normal once its seconds have passed");
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void TheSettingsAreSavedUnderTheKitNameAndPauseStaysOnWhileOpen()
        {
            Assert.That(_bootstrap.Settings, Is.Not.Null);
            Assert.That(_bootstrap.Settings.IsConfigured, Is.True);
            Assert.That(_bootstrap.Settings.Keys.Prefix, Is.EqualTo("Action3D"));
            Assert.That(_bootstrap.Settings.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(_bootstrap.Settings.State.KeepsEnabled(Controls.PausePath), Is.True);
            Assert.That(TimeScaleArbiter.Pause, Is.SameAs(_bootstrap.Settings));
        }

        [Test]
        public void PauseOpensAndClosesWithoutAnyUi()
        {
            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(TimeScaleArbiter.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(PauseState.FrozenTimeScale));

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void WhilePausedNeitherTheStepsNorTheCameraMove()
        {
            var game = _bootstrap.Game;
            var feet = game.Player.Feet;
            var yaw = _bootstrap.Orbit.Yaw;
            var pitch = _bootstrap.Orbit.Pitch;
            _bootstrap.TogglePause();

            _bootstrap.Advance(new Vector2(1f, 1f), new Vector2(40f, 40f), new InputFrame(new Vector2(0f, 1f), 0f, true, true), 0.5f);

            Assert.That(game.ElapsedSeconds, Is.Zero);
            Assert.That(game.Player.Feet, Is.EqualTo(feet));
            Assert.That(_bootstrap.Orbit.Yaw, Is.EqualTo(yaw));
            Assert.That(_bootstrap.Orbit.Pitch, Is.EqualTo(pitch));

            _bootstrap.TogglePause();
            _bootstrap.Advance(new Vector2(1f, 0f), Vector2.Zero, InputFrame.None, 0.5f);

            Assert.That(game.ElapsedSeconds, Is.GreaterThan(0.0), "steps again once closed");
            Assert.That(_bootstrap.Orbit.Yaw, Is.Not.EqualTo(yaw), "turns again once closed");
        }

        [Test]
        public void APressHeldBackForTheNextStepIsKeptWithoutAPause()
        {
            var jumps = Land();

            _bootstrap.Advance(Vector2.Zero, Vector2.Zero, new InputFrame(Vector2.Zero, 0f, true, false), 0f);
            _bootstrap.Advance(Vector2.Zero, Vector2.Zero, InputFrame.None, (float)_bootstrap.Content.Spec.StepSeconds * 2f);

            Assert.That(jumps.Count, Is.EqualTo(1), "a press in a frame with no step jumps on the next step");
        }

        [Test]
        public void APressHeldBackBeforeThePauseIsDroppedAfterIt()
        {
            var jumps = Land();

            _bootstrap.Advance(Vector2.Zero, Vector2.Zero, new InputFrame(Vector2.Zero, 0f, true, false), 0f);
            _bootstrap.TogglePause();
            _bootstrap.Advance(Vector2.Zero, Vector2.Zero, InputFrame.None, 0.1f);
            _bootstrap.TogglePause();
            _bootstrap.Advance(Vector2.Zero, Vector2.Zero, InputFrame.None, (float)_bootstrap.Content.Spec.StepSeconds * 2f);

            Assert.That(jumps, Is.Empty);
            Assert.That(_bootstrap.Game.ElapsedSeconds, Is.GreaterThan(0.0));
        }

        [Test]
        public void InvertingLookYTurnsTheCameraTheOtherWayUpAndDown()
        {
            var spec = _bootstrap.Orbit.Spec;
            var turn = spec.StickDegreesPerSecond * LookSeconds;
            Assert.That(spec.InvertPitch, Is.False, "the kit camera.json does not invert by itself");

            _bootstrap.Advance(new Vector2(0f, 1f), Vector2.Zero, InputFrame.None, LookSeconds);
            var lookedUp = _bootstrap.Orbit.Pitch;

            _bootstrap.Orbit.Reset(_bootstrap.Orbit.Yaw);
            AppliedControlSettings.Apply(ControlSettings.Default.WithInvertLookY(true));
            _bootstrap.Advance(new Vector2(0f, 1f), Vector2.Zero, InputFrame.None, LookSeconds);
            var inverted = _bootstrap.Orbit.Pitch;

            Assert.That(lookedUp, Is.EqualTo(spec.StartPitch - turn).Within(1e-3f), "pushing up looks up, lowering the camera");
            Assert.That(inverted, Is.EqualTo(spec.StartPitch + turn).Within(1e-3f), "inverted, pushing up raises the camera");
        }

        [Test]
        public void TheMouseSensitivityScalesHowFarTheMouseTurnsTheCamera()
        {
            var spec = _bootstrap.Orbit.Spec;
            var yaw = _bootstrap.Orbit.Yaw;
            AppliedControlSettings.Apply(ControlSettings.Default.With(ControlValue.MouseSensitivity, 50));

            _bootstrap.Advance(Vector2.Zero, new Vector2(10f, 0f), InputFrame.None, LookSeconds);

            Assert.That(_bootstrap.Orbit.Yaw, Is.EqualTo(yaw + (10f * spec.PointerDegreesPerUnit * 0.5f)).Within(1e-3f));
        }

        [Test]
        public void PlayingAgainLeavesNoSlowedTimeOrPauseBehind()
        {
            Stomp();
            Arbiter("Tick", 0f, false);
            _bootstrap.TogglePause();

            _bootstrap.NewGame();
            Arbiter("Tick", 0f, false);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void DestroyingTheSceneLeavesNoSlowedTimeOrPauseBehind()
        {
            var settings = _bootstrap.Settings;
            Stomp();
            Arbiter("Tick", 0f, false);
            _bootstrap.TogglePause();

            // Play では同じ GameObject の KitHost の OnDestroy も走る。
            Call("OnDestroy");
            Release(_bootstrap.Host);
            Arbiter("Tick", 0f, false);

            Assert.That(settings.IsOpen, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(TimeScaleArbiter.Pause, Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_bootstrap.Controls, Is.Null);
        }

        [Test]
        public void TheFeedbackAndSoundsAreTheKitHostsPartsSavedUnderTheKitName()
        {
            var host = _bootstrap.Host;

            Assert.That(host, Is.Not.Null);
            Assert.That(host.IsPrepared, Is.True);
            Assert.That(host.Options.KeyPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
            Assert.That(_bootstrap.Feedback, Is.SameAs(host.Feedback));
            Assert.That(_bootstrap.Settings, Is.SameAs(host.PauseMenu));
            Assert.That(_bootstrap.Sounds, Is.SameAs(host.Sounds));
            Assert.That(_bootstrap.Feedback.Sounds, Is.SameAs(_bootstrap.Sounds));
            Assert.That(_bootstrap.GetComponents<FeedbackPlayer>(), Has.Length.EqualTo(1));
            Assert.That(_bootstrap.GetComponents<SettingsMenuHost>(), Has.Length.EqualTo(1));
            Assert.That(TimeScaleArbiter.Rule, Is.EqualTo(SlowMotion.On), "a single-player kit lets the hit stop slow time");
        }

        [TestCaseSource(nameof(EventSounds))]
        public void EachEventPlaysItsOwnSoundKey(string handler, object[] arguments, string[] keys)
        {
            var played = Played(() => Handler(handler, arguments));

            Assert.That(played, Is.EquivalentTo(keys));
        }

        [Test]
        public void FallingPlaysTheFellAndTheHurtSoundsButOnlyTheFellRumble()
        {
            var played = Played(() =>
            {
                Handler("OnFell", null, null);
                Handler("OnPlayerHurt", _bootstrap.Content.Spec.FallDamage, Game.FallSourceId);
            });

            Assert.That(played, Is.EquivalentTo(new[] { SoundKeys.Fell, SoundKeys.Hurt }));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty, "the playerHurt hit stop is not added to a fall");
        }

        [Test]
        public void StompingAnEnemyPlaysTheStompSoundAndTheHitStopFromOneFeedbackRow()
        {
            Assert.That(_bootstrap.FeedbackSpec.Find(FeedbackKeys.EnemyStomped).Sound, Is.EqualTo(SoundKeys.Stomp));

            var played = Played(Stomp);

            Assert.That(played, Is.EquivalentTo(new[] { SoundKeys.Stomp }));
            Assert.That(TimeScaleArbiter.Requests.Select(r => r.Reason), Is.EqualTo(new[] { _bootstrap.Feedback.HitStopSpec.Reason }));
        }

        [Test]
        public void AJumpPressedInTheGamePlaysTheJumpSound()
        {
            var jumps = Land();

            var played = Played(() => _bootstrap.Advance(Vector2.Zero, Vector2.Zero, new InputFrame(Vector2.Zero, 0f, true, true), (float)_bootstrap.Content.Spec.StepSeconds * 2f));

            Assert.That(jumps, Has.Count.EqualTo(1));
            Assert.That(played, Is.EquivalentTo(new[] { SoundKeys.Jump }));
        }

        [Test]
        public void WithNoClipsEveryKeyIsKnownSoNoSoundWarnsAndNothingPlays()
        {
            _bootstrap.Sounds.Catalog = Track(ScriptableObject.CreateInstance<SoundCatalog>());

            foreach (var key in SoundKeys.All)
            {
                _now += 10.0;
                Assert.That(_bootstrap.Sounds.Play(key), Is.False, key);
                Assert.That(_bootstrap.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip), key + " is in sounds.json, so it is not warned about as unknown");
            }

            Assert.That(_bootstrap.Sounds.ActiveVoices, Is.Zero);
        }

        [Test]
        public void EveryFeedbackRowThatPlaysASoundIsInTheSoundJson()
        {
            foreach (var entry in _bootstrap.FeedbackSpec.Feedbacks.Where(f => f.HasSound))
            {
                Assert.That(_bootstrap.SoundSpec.Find(entry.Sound), Is.Not.Null, entry.Key);
            }
        }

        [Test]
        public void ARestartPressedAtTheEndStartsOverWithThePauseItOpenedClosed()
        {
            var game = _bootstrap.Game;

            // 終わった後の Start は Restart と Pause の両方に当たり、Update で遊び直しを預けた後に KitHost がポーズを開く。
            typeof(Bootstrap).GetField("_restartPending", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_bootstrap, true);
            _bootstrap.TogglePause();
            Call("LateUpdate");

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_bootstrap.Game, Is.SameAs(game));
            Assert.That(game.ElapsedSeconds, Is.Zero);

            Call("LateUpdate");
            Assert.That(_bootstrap.Game, Is.SameAs(game), "the restart is taken only once");
        }

        private static IEnumerable<TestCaseData> EventSounds()
        {
            yield return new TestCaseData("OnStarTaken", new object[] { null, null, true }, new[] { SoundKeys.Star });
            yield return new TestCaseData("OnCoinTaken", new object[] { null, null }, new[] { SoundKeys.Coin });
            yield return new TestCaseData("OnDoorOpened", new object[] { null, null }, new[] { SoundKeys.DoorOpened });
            yield return new TestCaseData("OnEnemyStomped", new object[] { null }, new[] { SoundKeys.Stomp });
            yield return new TestCaseData("OnFell", new object[] { null, null }, new[] { SoundKeys.Fell });
            yield return new TestCaseData("OnPlayerHurt", new object[] { 1, "only.walker" }, new[] { SoundKeys.Hurt });
            yield return new TestCaseData("OnPlayerHurt", new object[] { 1, Game.FallSourceId }, new[] { SoundKeys.Hurt });
            yield return new TestCaseData("OnLifeLost", new object[] { 2 }, new string[0]);
            yield return new TestCaseData("OnEnded", new object[] { Outcome.Won }, new[] { SoundKeys.Won });
            yield return new TestCaseData("OnEnded", new object[] { Outcome.Lost }, new[] { SoundKeys.Lost });
            yield return new TestCaseData("OnPlayerMoved", new object[] { PlayerEvent.Jumped }, new[] { SoundKeys.Jump });
            yield return new TestCaseData("OnPlayerMoved", new object[] { PlayerEvent.DoubleJumped }, new[] { SoundKeys.Jump });
            yield return new TestCaseData("OnPlayerMoved", new object[] { PlayerEvent.WallJumped }, new[] { SoundKeys.Jump });
            yield return new TestCaseData("OnPlayerMoved", new object[] { PlayerEvent.PoundStarted }, new[] { SoundKeys.Pound });
            yield return new TestCaseData("OnPlayerMoved", new object[] { PlayerEvent.PoundLanded }, new string[0]);
        }

        // Edit Mode では OnDestroy が走らないので、KitHost が全体へ入れたポーズと機器の聞き取りを外す口を反射で呼ぶ。
        private static void Release(KitHost host)
        {
            typeof(KitHost).GetMethod("Release", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);
        }

        // 鳴っている音源のクリップの名前。カタログのクリップはキーと同じ名前にしてある。
        private string[] Played(Action act)
        {
            var sounds = _bootstrap.Sounds;
            sounds.StopAll();
            _now += 10.0;
            act();
            return sounds.GetComponentsInChildren<AudioSource>(true).Where(s => s.clip != null).Select(s => s.clip.name).ToArray();
        }

        // Game の出来事を 1 つずつ起こすには場面を組む手間が掛かるので、Bootstrap の受け手を直に呼ぶ。
        private void Handler(string name, params object[] arguments)
        {
            var method = typeof(Bootstrap).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, name);
            method.Invoke(_bootstrap, arguments);
        }

        private SoundCatalog Catalog()
        {
            var catalog = Track(ScriptableObject.CreateInstance<SoundCatalog>());
            catalog.Clips = SoundKeys.All.Select(key => new LookEntry<AudioClip>(key, Track(AudioClip.Create(key, 44100, 1, 44100, false)))).ToList();
            return catalog;
        }

        private T Track<T>(T made)
            where T : Object
        {
            _made.Add(made);
            return made;
        }

        // TimeScaleArbiter の Tick と ResetState は core のテストにしか見せていないので、Edit Mode で常駐の Update の代わりに呼ぶため反射で呼ぶ。
        private static void Arbiter(string method, params object[] arguments)
        {
            var found = typeof(TimeScaleArbiter).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(found, Is.Not.Null, "TimeScaleArbiter." + method);
            found.Invoke(null, arguments);
        }

        // 敵の頭より上から落として踏む。
        private void Stomp()
        {
            var game = _bootstrap.Game;
            var stomped = 0;
            game.EnemyStomped += _ => stomped++;
            game.Player.Place(new Vector3(0f, 3f, 5f));
            for (var i = 0; i < 120 && stomped == 0; i++)
            {
                game.Step(InputFrame.None);
            }

            Assert.That(stomped, Is.EqualTo(1));
        }

        // 床に立たせてから、跳んだ数を数え始める。
        private List<PlayerEvent> Land()
        {
            _bootstrap.Advance(Vector2.Zero, Vector2.Zero, InputFrame.None, 0.5f);
            Assert.That(_bootstrap.Game.Player.Grounded, Is.True);
            var jumps = new List<PlayerEvent>();
            _bootstrap.Game.PlayerMoved += events =>
            {
                if ((events & PlayerEvent.Jumped) != 0)
                {
                    jumps.Add(events);
                }
            };

            return jumps;
        }

        private void Call(string message)
        {
            typeof(Bootstrap).GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_bootstrap, null);
        }

        private sealed class EmptyStorage : ISaveStorage
        {
            public bool TryRead(string slot, out string text)
            {
                text = null;
                return false;
            }

            public void Write(string slot, string text)
            {
            }

            public void Delete(string slot)
            {
            }
        }
    }
}

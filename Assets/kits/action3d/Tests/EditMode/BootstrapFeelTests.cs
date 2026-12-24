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

            Call("Awake");
            Call("Start");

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

            Call("OnDestroy");
            Arbiter("Tick", 0f, false);

            Assert.That(settings.IsOpen, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(TimeScaleArbiter.Pause, Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_bootstrap.Controls, Is.Null);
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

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
    // 手触りとポーズを Bootstrap の流れごと確かめる。Edit Mode では Unity が Awake・Start・Update を呼ばないので、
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
                Assert.That(read.HasScreenEffect, Is.False, key + ": the kit scene has no screen effects to play");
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
        public void KeepPauseAddsThePauseActionOnceAndKeepsTheRest()
        {
            var spec = new SettingsMenuSpec(timeMode: PauseTimeMode.KeepRunning);

            var kept = Bootstrap.KeepPause(spec);

            Assert.That(kept.KeepEnabled, Is.EqualTo(new List<string> { Controls.PausePath }));
            Assert.That(kept.TimeMode, Is.EqualTo(PauseTimeMode.KeepRunning));
            Assert.That(kept.Pages, Is.EqualTo(spec.Pages));
            Assert.That(Bootstrap.KeepPause(kept), Is.SameAs(kept));
            Assert.Throws<System.ArgumentNullException>(() => Bootstrap.KeepPause(null));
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

        private void Call(string method)
        {
            typeof(Bootstrap).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_bootstrap, null);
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

using System;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update と OnEnable が走らないので、Tick と ScreenEffects.Step を直接呼ぶ。
    public sealed class FeedbackPlayerTests
    {
        private const float Frame = 0.016f;

        private static readonly ScreenEffectWeights _hitWeights = new ScreenEffectWeights(0f, 0f, 0.6f, 0.4f, 0f, 0f, 0f);

        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private Func<bool> _networkSessionBefore;
        private IPauseState _pauseBefore;
        private bool _dedicatedServerBefore;
        private IScreenEffectSink _sinkBefore;
        private GameObject _host;
        private FeedbackPlayer _player;
        private ScreenEffects _effects;
        private ControlSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _networkSessionBefore = TimeScaleArbiter.NetworkSessionSource;
            _pauseBefore = TimeScaleArbiter.Pause;
            _dedicatedServerBefore = TimeScaleArbiter.IsDedicatedServer;
            _sinkBefore = ScreenEffects.Sink;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = null;
            TimeScaleArbiter.Pause = null;
            TimeScaleArbiter.IsDedicatedServer = false;
            ScreenEffects.Sink = new SilentSink();

            _host = new GameObject("FeedbackPlayerTests");
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _host);
            _effects = _host.AddComponent<ScreenEffects>();
            _effects.Use(ScreenEffectSpec.Default);

            _settings = ControlSettings.Default;
            _player = _host.AddComponent<FeedbackPlayer>();
            _player.ScreenEffects = _effects;
            _player.SettingsSource = () => _settings;
            _player.ActiveDevice = InputDeviceKind.Gamepad;
            _player.Use(HitStopSpec.Default);
            _player.Use(new FeedbackSpec(new[]
            {
                new FeedbackEntry("hit.heavy", HitStopSpec.HeavyId, new RumblePulse(0.8f, 0.4f, 0.2f), ScreenEffectSpec.HitId),
                new FeedbackEntry("hit.light", HitStopSpec.LightId, new RumblePulse(0.2f, 0.1f, 0.1f), ScreenEffectSpec.ExplosionId),
                new FeedbackEntry("step"),
                new FeedbackEntry("typo", "nope"),
            }));
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }

            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = _networkSessionBefore;
            TimeScaleArbiter.Pause = _pauseBefore;
            TimeScaleArbiter.IsDedicatedServer = _dedicatedServerBefore;
            ScreenEffects.Sink = _sinkBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
        }

        [Test]
        public void EachKeyPlaysItsHitStopRumbleAndScreenEffect()
        {
            LogAssert.Expect(LogType.Log, "[TimeScale] accepted reason=hitStop scale=0.02 seconds=0.12 slowest=0.02");
            LogAssert.Expect(LogType.Log, "[Rumble] pulse source=feedback low=0.800 high=0.400 seconds=0.20 key=hit.heavy");
            LogAssert.Expect(LogType.Log, "[ScreenEffects] pulse id=hit");

            Assert.That(_player.Play("hit.heavy"), Is.True);
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_player.HitStopRemainingSeconds, Is.EqualTo(0.12f));
            Assert.That(_player.LastOutput, Is.EqualTo(new RumbleMotors(0.8f, 0.4f)));
            Assert.That(_effects.Current, Is.EqualTo(_hitWeights));
        }

        [Test]
        public void AnotherKeyPlaysItsOwnValues()
        {
            LogAssert.Expect(LogType.Log, "[TimeScale] accepted reason=hitStop scale=0.1 seconds=0.04 slowest=0.1");
            LogAssert.Expect(LogType.Log, "[Rumble] pulse source=feedback low=0.200 high=0.100 seconds=0.10 key=hit.light");
            LogAssert.Expect(LogType.Log, "[ScreenEffects] pulse id=explosion");

            Assert.That(_player.Play(" hit.light "), Is.True);
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(HitStopScale(), Is.EqualTo(0.1f));
            Assert.That(_player.LastOutput, Is.EqualTo(new RumbleMotors(0.2f, 0.1f)));
            Assert.That(_effects.Current, Is.EqualTo(new ScreenEffectWeights(0f, 0.5f, 0.5f, 0f, 0.4f, 0.8f, 0f)));
        }

        [Test]
        public void AKeyWithNothingWrittenPlaysNothing()
        {
            Assert.That(_player.Play("step"), Is.True);
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_player.ActivePulses, Is.Zero);
            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(_effects.Current, Is.EqualTo(ScreenEffectWeights.Zero));
        }

        [Test]
        public void TurningRumbleOffInTheSettingsStopsOnlyTheRumble()
        {
            _settings = ControlSettings.Default.WithRumbleEnabled(false);

            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(_player.ActivePulses, Is.Zero);
            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_effects.Current, Is.EqualTo(_hitWeights));
        }

        [Test]
        public void ZeroRumbleStrengthStopsOnlyTheRumble()
        {
            _settings = ControlSettings.Default.WithRumbleStrength(0);

            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_effects.Current, Is.EqualTo(_hitWeights));
        }

        [Test]
        public void TurningRumbleOffWhileItRunsStopsTheMotors()
        {
            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            _settings = _settings.WithRumbleEnabled(false);
            LogAssert.Expect(LogType.Log, "[Rumble] stopped reason=settingsOff");

            _player.Tick(Frame, false);

            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(_player.ActivePulses, Is.Zero);
        }

        [Test]
        public void TheSettingsStrengthScalesTheRumble()
        {
            _settings = ControlSettings.Default.WithRumbleStrength(50);

            _player.Play("hit.heavy");
            _player.Tick(Frame, false);

            Assert.That(_player.LastOutput.Low, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(_player.LastOutput.High, Is.EqualTo(0.2f).Within(1e-6f));
        }

        [Test]
        public void PausingPutsTheRumbleToZeroAndDropsIt()
        {
            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            LogAssert.Expect(LogType.Log, "[Rumble] stopped reason=paused");

            _player.Tick(Frame, true);
            var afterPause = _player.LastOutput;
            _player.Tick(Frame, false);

            Assert.That(afterPause, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(_player.ActivePulses, Is.Zero);
            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero), "the rumble does not come back after the pause");
        }

        [Test]
        public void AKeyPlayedWhilePausedDoesNotRumble()
        {
            var pause = new FakePause { IsOpen = true };
            TimeScaleArbiter.Pause = pause;

            _player.Play("hit.heavy");
            pause.IsOpen = false;
            _player.Tick(Frame, false);

            Assert.That(_player.ActivePulses, Is.Zero);
            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
        }

        [Test]
        public void KeyboardAndMouseDoesNotRumbleButPlaysTheRest()
        {
            _player.ActiveDevice = InputDeviceKind.KeyboardMouse;

            _player.Play("hit.heavy");
            _player.ActiveDevice = InputDeviceKind.Gamepad;
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(_player.ActivePulses, Is.Zero, "a hit taken with the mouse is not kept for when the gamepad comes back");
            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_effects.Current, Is.EqualTo(_hitWeights));
        }

        [Test]
        public void SwitchingToKeyboardAndMouseStopsTheMotors()
        {
            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            _player.ActiveDevice = InputDeviceKind.KeyboardMouse;
            LogAssert.Expect(LogType.Log, "[Rumble] stopped reason=keyboardMouse");

            _player.Tick(Frame, false);

            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
        }

        [Test]
        public void TheRumbleStopsWhenItRunsOut()
        {
            _player.Play("hit.heavy");
            _player.Tick(0.25f, false);
            LogAssert.Expect(LogType.Log, "[Rumble] stopped reason=expired");

            _player.Tick(Frame, false);

            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
        }

        [Test]
        public void AShorterHitStopKeepsTheLongerOne()
        {
            _player.Play("hit.heavy");
            LogAssert.Expect(LogType.Log, "[HitStop] keptLonger strength=light scale=0.1 seconds=0.04");

            _player.Play("hit.light");

            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_player.HitStopRemainingSeconds, Is.EqualTo(0.12f));
        }

        [Test]
        public void ALongerHitStopReplacesTheShorterOne()
        {
            _player.Play("hit.light");

            _player.Play("hit.heavy");

            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_player.HitStopRemainingSeconds, Is.EqualTo(0.12f));
        }

        [Test]
        public void ARefusedHitStopStillPlaysTheRumbleAndTheScreenEffect()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.Off, _host);
            LogAssert.Expect(LogType.Warning, "[TimeScale] refused reason=hitStop scale=0.02 seconds=0.12 because=slowMotionOff");

            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_player.LastOutput, Is.EqualTo(new RumbleMotors(0.8f, 0.4f)));
            Assert.That(_effects.Current, Is.EqualTo(_hitWeights));
        }

        [Test]
        public void AnUnknownKeyPlaysNothingAndWarnsOncePerKey()
        {
            LogAssert.Expect(LogType.Warning, "[Feedback] unknown key 'missing'; add it to the feedbacks of the feedback data");
            LogAssert.Expect(LogType.Warning, "[Feedback] unknown key 'other'; add it to the feedbacks of the feedback data");

            var warnings = CountLogs(LogType.Warning, "[Feedback] unknown key", () =>
            {
                Assert.That(_player.Play("missing"), Is.False);
                Assert.That(_player.Play("missing"), Is.False);
                Assert.That(_player.Play("other"), Is.False);
            });
            _player.Tick(Frame, false);
            _effects.Step(0f);

            Assert.That(warnings, Is.EqualTo(2));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_player.ActivePulses, Is.Zero);
            Assert.That(_effects.Current, Is.EqualTo(ScreenEffectWeights.Zero));
        }

        [Test]
        public void NewDataWarnsAboutAnUnknownKeyAgain()
        {
            LogAssert.Expect(LogType.Warning, "[Feedback] unknown key 'missing'; add it to the feedbacks of the feedback data");
            LogAssert.Expect(LogType.Warning, "[Feedback] unknown key 'missing'; add it to the feedbacks of the feedback data");

            var warnings = CountLogs(LogType.Warning, "[Feedback] unknown key", () =>
            {
                _player.Play("missing");
                _player.Use(FeedbackSpec.Default);
                _player.Play("missing");
            });

            Assert.That(warnings, Is.EqualTo(2));
        }

        [Test]
        public void AnUnknownHitStopStrengthWarnsOnce()
        {
            LogAssert.Expect(LogType.Warning, "[HitStop] unknownStrength strength=nope; add it to the strengths of the hit stop data");

            var warnings = CountLogs(LogType.Warning, "[HitStop] unknownStrength", () =>
            {
                Assert.That(_player.Play("typo"), Is.True);
                _player.Play("typo");
            });

            Assert.That(warnings, Is.EqualTo(1));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void TheScreenEffectsGetTheAccessibilitySettings()
        {
            var reduced = AccessibilitySettings.Default.WithReduceMotion(true);
            _settings = ControlSettings.Default.WithAccessibility(reduced);

            _player.Play("hit.heavy");

            Assert.That(_effects.Accessibility, Is.SameAs(_settings.Accessibility));
            Assert.That(_effects.Accessibility.MotionScale, Is.LessThan(1f));
        }

        [Test]
        public void TheAccessibilitySettingsFollowTheSettingsEveryTick()
        {
            _settings = ControlSettings.Default.WithAccessibility(AccessibilitySettings.Default.WithReduceMotion(true));

            _player.Tick(Frame, false);

            Assert.That(_effects.Accessibility, Is.SameAs(_settings.Accessibility));
        }

        [Test]
        public void WithoutScreenEffectsTheRestStillPlaysAndItWarnsOnce()
        {
            _player.ScreenEffects = null;
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Feedback\] 'FeedbackPlayerTests' has no ScreenEffects; screen effects are not played$"));

            _player.Play("hit.heavy");
            _player.Play("hit.heavy");
            _player.Tick(Frame, false);

            Assert.That(HitStopScale(), Is.EqualTo(0.02f));
            Assert.That(_player.LastOutput, Is.EqualTo(new RumbleMotors(0.8f, 0.4f)));
        }

        [Test]
        public void StopRumbleDropsThePulsesAndStopsTheMotors()
        {
            _player.Play("hit.heavy");
            _player.Tick(Frame, false);
            LogAssert.Expect(LogType.Log, "[Rumble] stopped reason=disabled");

            _player.StopRumble(GamepadMotors.StopDisabled);

            Assert.That(_player.ActivePulses, Is.Zero);
            Assert.That(_player.LastOutput, Is.EqualTo(RumbleMotors.Zero));
        }

        [Test]
        public void ReadingBrokenDataLogsTheItemAndPlaysNothing()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Feedback\] .*feedbacks\[0\]\.rumble\.low.*; no feedback is played$", RegexOptions.Singleline));

            var spec = FeedbackPlayer.ReadSpec("{\"feedbacks\": [{\"key\": \"hit\", \"rumble\": {\"low\": 2, \"high\": 0, \"seconds\": 0.1}}]}", "feedback.json");

            Assert.That(spec, Is.SameAs(FeedbackSpec.Default));
        }

        [Test]
        public void UseRefusesNull()
        {
            Assert.Throws<ArgumentNullException>(() => _player.Use((FeedbackSpec)null));
            Assert.Throws<ArgumentNullException>(() => _player.Use((HitStopSpec)null));
        }

        [Test]
        public void TickRejectsAnInvalidTime()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.Tick(-1f, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.Tick(float.NaN, false));
        }

        // LogAssert は同じ文が何度出たかを数えないので、1 度だけかは受けたログを数えて確かめる。
        private static int CountLogs(LogType type, string prefix, Action act)
        {
            var count = 0;
            void Count(string message, string stackTrace, LogType received)
            {
                if (received == type && message.StartsWith(prefix, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            Application.logMessageReceived += Count;
            try
            {
                act();
            }
            finally
            {
                Application.logMessageReceived -= Count;
            }

            return count;
        }

        private static float HitStopScale()
        {
            var request = TimeScaleArbiter.Requests.Single(r => r.Reason == HitStopSpec.DefaultReason);
            return request.Scale;
        }

        private sealed class SilentSink : IScreenEffectSink
        {
            public void Apply(ScreenEffectWeights weights)
            {
            }
        }

        private sealed class FakePause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}

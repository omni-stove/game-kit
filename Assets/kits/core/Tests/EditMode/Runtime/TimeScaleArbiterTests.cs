using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では常駐の Update が走らないので、TimeScaleArbiter.Tick を直接呼ぶ。
    public sealed class TimeScaleArbiterTests
    {
        private const string Reason = "test";

        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private Func<bool> _networkSessionBefore;
        private IPauseState _pauseBefore;
        private bool _dedicatedServerBefore;
        private GameObject _owner;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _networkSessionBefore = TimeScaleArbiter.NetworkSessionSource;
            _pauseBefore = TimeScaleArbiter.Pause;
            _dedicatedServerBefore = TimeScaleArbiter.IsDedicatedServer;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = null;
            TimeScaleArbiter.Pause = null;
            TimeScaleArbiter.IsDedicatedServer = false;
            _owner = new GameObject("TimeScaleOwner");
        }

        [TearDown]
        public void TearDown()
        {
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = _networkSessionBefore;
            TimeScaleArbiter.Pause = _pauseBefore;
            TimeScaleArbiter.IsDedicatedServer = _dedicatedServerBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
            if (_owner != null)
            {
                Object.DestroyImmediate(_owner);
            }
        }

        [Test]
        public void ARequestIsRefusedAndLoggedWhileTheRuleIsOff()
        {
            LogAssert.Expect(LogType.Warning, "[TimeScale] refused reason=test scale=0.5 seconds=2 because=slowMotionOff");

            Assert.That(TimeScaleArbiter.Request(Reason, 0.5f, 2f), Is.EqualTo(TimeScaleRefusal.RuleOff));

            TimeScaleArbiter.Tick(0.1f, false);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void ARequestIsRefusedDuringANetworkSessionEvenWhenTheRuleIsOn()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            TimeScaleArbiter.NetworkSessionSource = () => true;
            LogAssert.Expect(LogType.Warning, "[TimeScale] refused reason=test scale=0.5 seconds=2 because=networkSession");

            Assert.That(TimeScaleArbiter.Request(Reason, 0.5f, 2f), Is.EqualTo(TimeScaleRefusal.NetworkSession));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void ADedicatedServerCountsAsANetworkSessionWithoutASource()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            Assert.That(TimeScaleArbiter.IsNetworkSession, Is.False);

            TimeScaleArbiter.IsDedicatedServer = true;
            LogAssert.Expect(LogType.Warning, "[TimeScale] refused reason=test scale=0.5 seconds=2 because=networkSession");

            Assert.That(TimeScaleArbiter.IsNetworkSession, Is.True);
            Assert.That(TimeScaleArbiter.Request(Reason, 0.5f, 2f), Is.EqualTo(TimeScaleRefusal.NetworkSession));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void ADedicatedServerWinsOverASourceThatSaysOffline()
        {
            TimeScaleArbiter.NetworkSessionSource = () => false;
            TimeScaleArbiter.IsDedicatedServer = true;

            Assert.That(TimeScaleArbiter.IsNetworkSession, Is.True);
        }

        [Test]
        public void ASourceThatThrowsCountsAsANetworkSession()
        {
            TimeScaleArbiter.NetworkSessionSource = () => throw new InvalidOperationException("boom");
            LogAssert.Expect(LogType.Error, "[TimeScale] NetworkSessionSource threw; treating this as a network session: boom");
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");

            Assert.That(TimeScaleArbiter.IsNetworkSession, Is.True);
        }

        [Test]
        public void InvalidRequestsThrowEvenWhenTheRuleIsOff()
        {
            Assert.Throws<ArgumentException>(() => TimeScaleArbiter.Request(null, 0.5f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => TimeScaleArbiter.Request(Reason, 0f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => TimeScaleArbiter.Request(Reason, 0.5f, -1f));
        }

        [Test]
        public void AnAcceptedRequestSlowsTimeAndRestoresItWhenItExpires()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);

            Assert.That(TimeScaleArbiter.Request(Reason, 0.5f, 2f), Is.EqualTo(TimeScaleRefusal.None));
            Assert.That(TimeScaleArbiter.Instance, Is.Null, "Edit Mode does not leave a resident object behind");

            LogAssert.Expect(LogType.Log, "[TimeScale] set timeScale=0.5 fixedDeltaTime=0.01");
            TimeScaleArbiter.Tick(0.5f, false);
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.01f).Within(1e-6f));

            LogAssert.Expect(LogType.Log, "[TimeScale] expired reason=test");
            LogAssert.Expect(LogType.Log, "[TimeScale] restored timeScale=1 fixedDeltaTime=0.02");
            TimeScaleArbiter.Tick(1.5f, false);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.02f).Within(1e-6f));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void PauseWinsAndTheRequestedScaleComesBackAfterResume()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            TimeScaleArbiter.Request(Reason, 0.5f, 2f);
            TimeScaleArbiter.Tick(0f, false);

            // 時間を止める一時停止 (PauseTimeMode.Freeze) と同じく、開くと 0 にし、閉じると開く前の値へ戻す。
            Time.timeScale = 0f;
            LogAssert.Expect(LogType.Log, "[TimeScale] paused; holding 1 request(s)");
            TimeScaleArbiter.Tick(30f, true);
            Assert.That(Time.timeScale, Is.EqualTo(0f), "the pause keeps time stopped");
            Assert.That(TimeScaleArbiter.Requests[0].RemainingSeconds, Is.EqualTo(2f), "the clock does not run while paused");

            Time.timeScale = 0.5f;
            LogAssert.Expect(LogType.Log, "[TimeScale] resumed; 1 request(s) remain");
            TimeScaleArbiter.Tick(1f, false);
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));

            TimeScaleArbiter.Tick(1f, false);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.02f).Within(1e-6f));
        }

        [Test]
        public void ARequestCancelledDuringPauseIsRestoredAfterResume()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            TimeScaleArbiter.Request(Reason, 0.5f, 2f);
            TimeScaleArbiter.Tick(0f, false);
            Time.timeScale = 0f;
            TimeScaleArbiter.Tick(0.1f, true);

            Assert.That(TimeScaleArbiter.Cancel(Reason), Is.True);
            Time.timeScale = 0.5f;
            TimeScaleArbiter.Tick(0.1f, false);

            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(0.02f).Within(1e-6f));
        }

        [Test]
        public void IsPausedReadsThePauseTheGameHandsOver()
        {
            Assert.That(TimeScaleArbiter.IsPaused, Is.False, "no pause handed over means not paused");

            var pause = new FakePause();
            TimeScaleArbiter.Pause = pause;
            Assert.That(TimeScaleArbiter.IsPaused, Is.False);

            pause.IsOpen = true;
            Assert.That(TimeScaleArbiter.IsPaused, Is.True);
        }

        [Test]
        public void ADestroyedPauseObjectCountsAsNotPaused()
        {
            var pause = _owner.AddComponent<PauseBehaviour>();
            pause.Open = true;
            TimeScaleArbiter.Pause = pause;
            Assert.That(TimeScaleArbiter.IsPaused, Is.True);

            Object.DestroyImmediate(pause);

            Assert.That(TimeScaleArbiter.IsPaused, Is.False);
        }

        [Test]
        public void APauseThatThrowsCountsAsNotPausedSoRequestsStillRunOut()
        {
            TimeScaleArbiter.Pause = new ThrowingPause();
            LogAssert.Expect(LogType.Error, "[TimeScale] Pause.IsOpen threw; treating the game as not paused: boom");
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");

            Assert.That(TimeScaleArbiter.IsPaused, Is.False);
        }

        [Test]
        public void ResetOnPlayForgetsWhatTheGameHandedOver()
        {
            TimeScaleArbiter.Pause = new FakePause();
            TimeScaleArbiter.IsDedicatedServer = true;
            TimeScaleArbiter.NetworkSessionSource = () => true;

            typeof(TimeScaleArbiter)
                .GetMethod("ResetOnPlay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, null);

            Assert.That(TimeScaleArbiter.Pause, Is.Null);
            Assert.That(TimeScaleArbiter.IsDedicatedServer, Is.False);
            Assert.That(TimeScaleArbiter.NetworkSessionSource, Is.Null);
        }

        [Test]
        public void TurningTheRuleOffCancelsAndRestores()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            TimeScaleArbiter.Request(Reason, 0.5f, 2f);
            TimeScaleArbiter.Tick(0f, false);

            LogAssert.Expect(LogType.Log, "[TimeScale] cancelled reason=test because=slowMotionOff");
            TimeScaleArbiter.ApplyRules(SlowMotion.Off, _owner);
            TimeScaleArbiter.Tick(0f, false);

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void TheRuleLapsesWhenItsOwnerIsDestroyed()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            TimeScaleArbiter.Request(Reason, 0.5f, 2f);
            TimeScaleArbiter.Tick(0f, false);

            Object.DestroyImmediate(_owner);
            Assert.That(TimeScaleArbiter.Rule, Is.EqualTo(SlowMotion.Off));

            LogAssert.Expect(LogType.Log, "[TimeScale] cancelled reason=test because=" + TimeScaleArbiter.RuleOwnerGoneReason);
            TimeScaleArbiter.Tick(0f, false);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void ANetworkSessionThatStartsLaterCancelsTheRequests()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _owner);
            TimeScaleArbiter.Request(Reason, 0.5f, 2f);
            TimeScaleArbiter.Tick(0f, false);

            TimeScaleArbiter.NetworkSessionSource = () => true;
            TimeScaleArbiter.Tick(0f, false);

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void ApplyRulesRejectsMissingOrUnknownValues()
        {
            Assert.Throws<ArgumentNullException>(() => TimeScaleArbiter.ApplyRules(SlowMotion.On, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => TimeScaleArbiter.ApplyRules((SlowMotion)99, _owner));
        }

        [Test]
        public void KeepsTheLogTagAndObjectNameOfTheShooterKit()
        {
            Assert.That(TimeScaleArbiter.LogTag, Is.EqualTo("[TimeScale]"));
            Assert.That(TimeScaleArbiter.ObjectName, Is.EqualTo("TimeScaleArbiter"));
        }

        private sealed class FakePause : IPauseState
        {
            public bool IsOpen { get; set; }
        }

        private sealed class ThrowingPause : IPauseState
        {
            public bool IsOpen => throw new InvalidOperationException("boom");
        }
    }
}

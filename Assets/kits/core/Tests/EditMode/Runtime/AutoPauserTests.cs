using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class AutoPauserTests
    {
        private const int _gamepad = 11;
        private const int _otherGamepad = 12;

        private GameObject _host;
        private AutoPauser _pauser;
        private float _timeScale;
        private List<AutoPauseCause> _opened;

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
            Time.timeScale = 1f;
            _host = new GameObject("AutoPauserTests");
            _pauser = _host.AddComponent<AutoPauser>();
            _pauser.Use(AutoPauseSpec.Default);
            _opened = new List<AutoPauseCause>();
            _pauser.Opened += _opened.Add;
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }

            Time.timeScale = _timeScale;
        }

        [Test]
        public void LosingFocusOpensItsOwnPauseAndFreezesTime()
        {
            Assert.That(_pauser.OnFocusChanged(false), Is.True);

            Assert.That(_pauser.IsOpen, Is.True);
            Assert.That(_pauser.State.TimeMode, Is.EqualTo(PauseTimeMode.Freeze));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(_opened, Is.EqualTo(new[] { AutoPauseCause.FocusLost }));
        }

        [Test]
        public void ComingBackDoesNotClose()
        {
            _pauser.OnFocusChanged(false);
            _pauser.OnSuspendChanged(true);

            Assert.That(_pauser.OnFocusChanged(true), Is.False);
            Assert.That(_pauser.OnSuspendChanged(false), Is.False);

            Assert.That(_pauser.IsOpen, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(_opened, Is.EqualTo(new[] { AutoPauseCause.FocusLost }));
        }

        [Test]
        public void GainingFocusAtStartDoesNotOpen()
        {
            Assert.That(_pauser.OnFocusChanged(true), Is.False);

            Assert.That(_pauser.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_opened, Is.Empty);
        }

        [Test]
        public void SuspendingTheAppOpens()
        {
            Assert.That(_pauser.OnSuspendChanged(true), Is.True);

            Assert.That(_pauser.IsOpen, Is.True);
            Assert.That(_opened, Is.EqualTo(new[] { AutoPauseCause.AppSuspended }));
        }

        [Test]
        public void LosingOnlyTheUsedControllerOpens()
        {
            _pauser.NoteUsed(_gamepad);

            Assert.That(_pauser.UsedDeviceId, Is.EqualTo(_gamepad));
            Assert.That(_pauser.OnDeviceLost(_otherGamepad), Is.False);
            Assert.That(_pauser.IsOpen, Is.False);

            Assert.That(_pauser.OnDeviceLost(_gamepad), Is.True);
            Assert.That(_pauser.IsOpen, Is.True);
            Assert.That(_opened, Is.EqualTo(new[] { AutoPauseCause.ControllerLost }));
        }

        [Test]
        public void ACauseTurnedOffInTheSpecDoesNotOpen()
        {
            _pauser.Use(new AutoPauseSpec(onFocusLost: false, onAppSuspended: false, onControllerLost: false));
            _pauser.NoteUsed(_gamepad);

            Assert.That(_pauser.OnFocusChanged(false), Is.False);
            Assert.That(_pauser.OnSuspendChanged(true), Is.False);
            Assert.That(_pauser.OnDeviceLost(_gamepad), Is.False);

            Assert.That(_pauser.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_opened, Is.Empty);
        }

        [Test]
        public void APauseTheGameOpenedIsNotOpenedAgain()
        {
            var state = new PauseState(PauseTimeMode.Freeze, Array.Empty<string>());
            _pauser.Use(state);
            state.Open(1f, out _);

            Assert.That(_pauser.OnFocusChanged(false), Is.False);
            Assert.That(_opened, Is.Empty);
        }

        [Test]
        public void TheGamesPauseStateIsOpenedInPlaceOfItsOwn()
        {
            var state = new PauseState(PauseTimeMode.KeepRunning, Array.Empty<string>());
            _pauser.Use(state);

            Assert.That(_pauser.OnFocusChanged(false), Is.True);

            Assert.That(_pauser.State, Is.SameAs(state));
            Assert.That(state.IsOpen, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void HandingOverAPauseStateClosesItsOwnFirst()
        {
            _pauser.OnFocusChanged(false);
            var own = _pauser.State;

            _pauser.Use(new PauseState(PauseTimeMode.Freeze, Array.Empty<string>()));

            Assert.That(own.IsOpen, Is.False);
            Assert.That(_pauser.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void ClosingRestoresTheTimeScale()
        {
            Time.timeScale = 0.5f;
            _pauser.OnFocusChanged(false);

            Assert.That(_pauser.Close(), Is.True);

            Assert.That(_pauser.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
            Assert.That(_pauser.Close(), Is.False);
        }

        [Test]
        public void ClosingReturnsTheActionsTheGamesPauseStateSuspended()
        {
            var state = new PauseState(PauseTimeMode.Freeze, Array.Empty<string>());
            _pauser.Use(state);
            _pauser.OnFocusChanged(false);
            state.Suspend(new[] { "Fire", "Move" });

            Assert.That(_pauser.Close(out var actionsToEnable), Is.True);

            Assert.That(actionsToEnable, Is.EquivalentTo(new[] { "Fire", "Move" }));
        }

        [Test]
        public void AThrowingHandlerDoesNotStopTheOthers()
        {
            var after = 0;
            _pauser.Opened -= _opened.Add;
            _pauser.Opened += _ => throw new InvalidOperationException("boom");
            _pauser.Opened += _ => after++;
            LogAssert.Expect(LogType.Error, "[AutoPause] an Opened handler threw: boom");
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: boom"));

            Assert.That(_pauser.OnFocusChanged(false), Is.True);

            Assert.That(after, Is.EqualTo(1));
        }

        [Test]
        public void TheSpecIsReadFromTheJson()
        {
            var spec = AutoPauser.ReadSpec("{\"onFocusLost\": false}", "auto-pause");

            Assert.That(spec.OnFocusLost, Is.False);
            Assert.That(spec.OnAppSuspended, Is.True);
            Assert.That(spec.OnControllerLost, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MissingJsonUsesTheDefaultsQuietly()
        {
            Assert.That(AutoPauser.ReadSpec(null, "auto-pause"), Is.SameAs(AutoPauseSpec.Default));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BrokenJsonFallsBackToTheDefaults()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[AutoPause\] auto pause JSON 'auto-pause' item 'onFocusLost' .*; using the built-in defaults$", RegexOptions.Singleline));

            var spec = AutoPauser.ReadSpec("{\"onFocusLost\": 1}", "auto-pause");

            Assert.That(spec, Is.SameAs(AutoPauseSpec.Default));
        }

        [Test]
        public void TheAutoPauseLogsUnderItsTag()
        {
            Assert.That(AutoPauser.LogTag, Is.EqualTo("[AutoPause]"));
        }
    }
}

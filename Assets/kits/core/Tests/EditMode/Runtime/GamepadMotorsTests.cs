using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class GamepadMotorsTests
    {
        private GameObject _context;
        private Gamepad _first;
        private Gamepad _second;
        private Gamepad _current;
        private GamepadMotors _motors;
        private int _logs;

        [SetUp]
        public void SetUp()
        {
            _context = new GameObject("GamepadMotorsTests");
            _first = InputSystem.AddDevice<Gamepad>();
            _second = InputSystem.AddDevice<Gamepad>();
            _current = _first;
            _motors = new GamepadMotors(_context, () => _current);
            _logs = 0;
            Application.logMessageReceived += CountRumbleLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CountRumbleLog;
            InputSystem.RemoveDevice(_first);
            InputSystem.RemoveDevice(_second);
            if (_context != null)
            {
                Object.DestroyImmediate(_context);
            }
        }

        [Test]
        public void TheOutputIsKeptAndThePadRemembered()
        {
            _motors.Output(new RumbleMotors(0.4f, 0.2f), GamepadMotors.StopExpired);

            Assert.That(_motors.Applied, Is.EqualTo(new RumbleMotors(0.4f, 0.2f)));
            Assert.That(_motors.Pad, Is.SameAs(_first));
            Assert.That(_logs, Is.Zero);
        }

        [Test]
        public void StoppingLogsTheReasonOnceAndForgetsThePad()
        {
            _motors.Output(new RumbleMotors(0.4f, 0.2f), GamepadMotors.StopExpired);
            LogAssert.Expect(LogType.Log, "[Rumble] stopped reason=paused");

            _motors.Stop(GamepadMotors.StopPaused);
            _motors.Stop(GamepadMotors.StopPaused);
            _motors.Output(RumbleMotors.Zero, GamepadMotors.StopExpired);

            Assert.That(_logs, Is.EqualTo(1));
            Assert.That(_motors.Applied, Is.EqualTo(RumbleMotors.Zero));
            Assert.That(_motors.Pad, Is.Null);
        }

        [Test]
        public void StoppingWithNothingRunningDoesNotLog()
        {
            _motors.Stop(GamepadMotors.StopDisabled);

            Assert.That(_logs, Is.Zero);
            Assert.That(_motors.Applied, Is.EqualTo(RumbleMotors.Zero));
        }

        [Test]
        public void ASwitchedPadIsLoggedAndTakesOver()
        {
            _motors.Output(new RumbleMotors(0.4f, 0.2f), GamepadMotors.StopExpired);
            _current = _second;
            LogAssert.Expect(LogType.Log, $"[Rumble] device changed from={_first.name} to={_second.name}");

            _motors.Output(new RumbleMotors(0.4f, 0.2f), GamepadMotors.StopExpired);

            Assert.That(_logs, Is.EqualTo(1));
            Assert.That(_motors.Pad, Is.SameAs(_second));
            Assert.That(_motors.Applied, Is.EqualTo(new RumbleMotors(0.4f, 0.2f)));
        }

        [Test]
        public void APadUnpluggedWhileRumblingIsLoggedAsNone()
        {
            _motors.Output(new RumbleMotors(0.4f, 0.2f), GamepadMotors.StopExpired);
            _current = null;
            LogAssert.Expect(LogType.Log, $"[Rumble] device changed from={_first.name} to=none");

            _motors.Output(new RumbleMotors(0.4f, 0.2f), GamepadMotors.StopExpired);

            Assert.That(_motors.Pad, Is.Null);
        }

        [Test]
        public void TheCurrentPadSourceIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => new GamepadMotors(_context, null));
        }

        private void CountRumbleLog(string message, string stackTrace, LogType type)
        {
            if (message.StartsWith(RumbleLog.Tag, StringComparison.Ordinal))
            {
                _logs++;
            }
        }
    }
}

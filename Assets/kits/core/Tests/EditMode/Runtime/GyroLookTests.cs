using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using InputGyroscope = UnityEngine.InputSystem.Gyroscope;

namespace GameKit.Runtime.Tests
{
    public sealed class GyroLookTests
    {
        private static readonly ControlSettings _on = ControlSettings.Default.WithGyroEnabled(true);

        private InputGyroscope _device;
        private Vector3 _angularVelocity;
        private int _sourceCalls;

        [SetUp]
        public void SetUp()
        {
            _device = InputSystem.AddDevice<InputGyroscope>();
            InputSystem.EnableDevice(_device);
            _angularVelocity = Vector3.zero;
            _sourceCalls = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (_device != null && _device.added)
            {
                InputSystem.RemoveDevice(_device);
            }
        }

        [Test]
        public void TheDefaultSensitivityTurnsByTheAngularVelocityTimesTheFrameTime()
        {
            // 毎秒 x 1 rad・y 0.5 rad を 0.5 秒。感度は既定の 100%。
            var degrees = GyroLook.ToLookDegrees(new Vector3(1f, 0.5f, 3f), _on, 1f, 0.5f);

            Assert.That(degrees.x, Is.EqualTo(-14.3239f).Within(1e-3f), "turning the device left turns the view left");
            Assert.That(degrees.y, Is.EqualTo(28.6479f).Within(1e-3f));
        }

        [TestCase(10, -1.43239f, 2.86479f)]
        [TestCase(200, -28.6479f, 57.2958f)]
        [TestCase(500, -71.6197f, 143.2394f)]
        public void TheSensitivityMultipliesTheTurn(int percent, float yaw, float pitch)
        {
            var degrees = GyroLook.ToLookDegrees(new Vector3(1f, 0.5f, 0f), _on.WithGyroSensitivity(percent), 1f, 0.5f);

            Assert.That(degrees.x, Is.EqualTo(yaw).Within(1e-3f));
            Assert.That(degrees.y, Is.EqualTo(pitch).Within(1e-3f));
        }

        [Test]
        public void InvertGyroYFlipsOnlyTheVerticalTurn()
        {
            var inverted = GyroLook.ToLookDegrees(new Vector3(1f, 0.5f, 0f), _on.WithInvertGyroY(true), 1f, 0.5f);

            Assert.That(inverted.x, Is.EqualTo(-14.3239f).Within(1e-3f), "left and right stay as they are");
            Assert.That(inverted.y, Is.EqualTo(-28.6479f).Within(1e-3f));
        }

        [Test]
        public void TheSensitivityAndTheInvertBothApply()
        {
            var settings = _on.WithGyroSensitivity(200).WithInvertGyroY(true);

            var degrees = GyroLook.ToLookDegrees(new Vector3(1f, 0.5f, 0f), settings, 1f, 0.5f);

            Assert.That(degrees.x, Is.EqualTo(-28.6479f).Within(1e-3f));
            Assert.That(degrees.y, Is.EqualTo(-57.2958f).Within(1e-3f));
        }

        [Test]
        public void InvertLookYDoesNotFlipTheGyro()
        {
            var plain = GyroLook.ToLookDegrees(new Vector3(1f, 0f, 0f), _on, 1f, 0.5f);
            var stickInverted = GyroLook.ToLookDegrees(new Vector3(1f, 0f, 0f), _on.WithInvertLookY(true), 1f, 0.5f);

            Assert.That(stickInverted, Is.EqualTo(plain));
        }

        [Test]
        public void TheScaleMultipliesTheTurn()
        {
            var half = GyroLook.ToLookDegrees(new Vector3(0.2f, -0.4f, 0f), _on, 0.5f, 0.1f);

            Assert.That(half.x, Is.EqualTo(1.14592f).Within(1e-4f));
            Assert.That(half.y, Is.EqualTo(0.572958f).Within(1e-4f));
        }

        [Test]
        public void ReadsTheConnectedGyroscopeWhenOn()
        {
            var gyro = Gyro();
            _angularVelocity = new Vector3(1f, 0.5f, 0f);

            var degrees = gyro.ReadLookDegrees(_on.WithGyroSensitivity(200).WithInvertGyroY(true), true, 1f, 0.5f);

            Assert.That(degrees.x, Is.EqualTo(-28.6479f).Within(1e-3f));
            Assert.That(degrees.y, Is.EqualTo(-57.2958f).Within(1e-3f));
            Assert.That(gyro.Device, Is.SameAs(_device));
        }

        [Test]
        public void DoesNothingAndLeavesTheSensorAloneWhenOff()
        {
            var gyro = Gyro();
            _angularVelocity = new Vector3(1f, 1f, 1f);

            var degrees = gyro.ReadLookDegrees(ControlSettings.Default, true, 1f, 0.5f);

            Assert.That(degrees, Is.EqualTo(Vector2.zero));
            Assert.That(_sourceCalls, Is.Zero, "the gyroscope is not even looked up");
            Assert.That(gyro.Device, Is.Null);
        }

        [Test]
        public void TurnsOnlyWhileTheCallerSaysItIsActiveButKeepsTheSensor()
        {
            var gyro = Gyro();
            _angularVelocity = new Vector3(0.3f, 0.6f, 0f);

            var inactive = gyro.ReadLookDegrees(_on, false, 1f, 0.5f);
            var active = gyro.ReadLookDegrees(_on, true, 1f, 0.5f);

            Assert.That(inactive, Is.EqualTo(Vector2.zero));
            Assert.That(gyro.Device, Is.SameAs(_device), "the sensor stays held while inactive");
            Assert.That(active, Is.EqualTo(GyroLook.ToLookDegrees(_angularVelocity, _on, 1f, 0.5f)));
            Assert.That(active, Is.Not.EqualTo(Vector2.zero));
        }

        [Test]
        public void WithoutAGyroscopeItDoesNothingAndSaysSoOnce()
        {
            var gyro = new GyroLook(() => null, _ => throw new AssertionException("nothing to read"));
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Gyro\] gyro look is on but no gyroscope is connected"));

            var first = gyro.ReadLookDegrees(_on, true, 1f, 0.5f);
            var second = gyro.ReadLookDegrees(_on, true, 1f, 0.5f);

            Assert.That(first, Is.EqualTo(Vector2.zero));
            Assert.That(second, Is.EqualTo(Vector2.zero));
            Assert.That(gyro.Device, Is.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ARemovedGyroscopeCountsAsNone()
        {
            var gyro = Gyro();
            _angularVelocity = new Vector3(1f, 0f, 0f);
            Assert.That(gyro.ReadLookDegrees(_on, true, 1f, 0.5f), Is.Not.EqualTo(Vector2.zero));
            InputSystem.RemoveDevice(_device);
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Gyro\] gyro look is on but no gyroscope is connected"));

            var degrees = gyro.ReadLookDegrees(_on, true, 1f, 0.5f);

            Assert.That(degrees, Is.EqualTo(Vector2.zero));
            Assert.That(gyro.Device, Is.Null);
        }

        [Test]
        public void EnablesADisabledSensorAndDisablesItWhenTurnedOff()
        {
            InputSystem.DisableDevice(_device);
            Assert.That(_device.enabled, Is.False);
            var gyro = Gyro();
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Gyro\] enabled the gyroscope"));

            gyro.ReadLookDegrees(_on, true, 1f, 0.5f);

            Assert.That(_device.enabled, Is.True);
            Assert.That(gyro.EnabledDevice, Is.True);

            LogAssert.Expect(LogType.Log, new Regex(@"^\[Gyro\] disabled the gyroscope"));
            gyro.ReadLookDegrees(ControlSettings.Default, true, 1f, 0.5f);

            Assert.That(_device.enabled, Is.False, "turning the gyro off stops the sensor it started");
            Assert.That(gyro.EnabledDevice, Is.False);
        }

        [Test]
        public void ReleaseLeavesASensorEnabledByAnotherPartOn()
        {
            Assert.That(_device.enabled, Is.True);
            var gyro = Gyro();
            gyro.ReadLookDegrees(_on, true, 1f, 0.5f);

            gyro.Release();

            Assert.That(_device.enabled, Is.True);
            Assert.That(gyro.EnabledDevice, Is.False);
        }

        [Test]
        public void ABrokenReadingDoesNotTurnTheView()
        {
            var gyro = Gyro();
            _angularVelocity = new Vector3(float.NaN, 1f, 0f);

            Assert.That(gyro.ReadLookDegrees(_on, true, 1f, 0.5f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void RejectsInvalidArguments()
        {
            var gyro = Gyro();

            Assert.Throws<ArgumentNullException>(() => new GyroLook(null, _ => Vector3.zero));
            Assert.Throws<ArgumentNullException>(() => new GyroLook(() => null, null));
            Assert.Throws<ArgumentNullException>(() => gyro.ReadLookDegrees(null, true, 1f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => gyro.ReadLookDegrees(_on, true, -1f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => gyro.ReadLookDegrees(_on, true, float.NaN, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => gyro.ReadLookDegrees(_on, true, float.PositiveInfinity, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => gyro.ReadLookDegrees(_on, true, 1f, -0.5f));
            Assert.Throws<ArgumentNullException>(() => GyroLook.ToLookDegrees(Vector3.one, null, 1f, 0.5f));
        }

        private GyroLook Gyro()
        {
            return new GyroLook(
                () =>
                {
                    _sourceCalls++;
                    return _device;
                },
                _ => _angularVelocity);
        }
    }
}

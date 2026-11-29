using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using InputGyroscope = UnityEngine.InputSystem.Gyroscope;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // GyroLook そのものの読み方は core の GyroLookTests で確かめるので、ここでは FirstPersonLook がそれをどうつなぐかと、照準中だけ効かせる shooter の決まりを確かめる。
    public sealed class GyroLookTests
    {
        private static readonly ControlSettings _on = ControlSettings.Default.WithGyroEnabled(true);

        private InputGyroscope _device;
        private Vector3 _angularVelocity;
        private int _sourceCalls;
        private GameObject _body;
        private Transform _pivot;
        private FirstPersonLook _look;
        private InputAction _action;

        [SetUp]
        public void SetUp()
        {
            _device = InputSystem.AddDevice<InputGyroscope>();
            InputSystem.EnableDevice(_device);
            _angularVelocity = Vector3.zero;
            _sourceCalls = 0;
            _body = new GameObject("Body");
            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(_body.transform, false);
            _look = _body.AddComponent<FirstPersonLook>();
            _action = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
        }

        [TearDown]
        public void TearDown()
        {
            _action.Dispose();
            Object.DestroyImmediate(_body);
            if (_device != null && _device.added)
            {
                InputSystem.RemoveDevice(_device);
            }
        }

        [Test]
        public void TheLookUsesTheGyroLookOfTheCoreKit()
        {
            Assert.That(typeof(FirstPersonLook).GetProperty(nameof(FirstPersonLook.Gyro)).PropertyType, Is.EqualTo(typeof(GyroLook)));
            Assert.That(typeof(GyroLook).Assembly.GetName().Name, Is.EqualTo("GameKit.Runtime"));
        }

        [Test]
        public void TheGyroIsActiveOnlyWhenOnAndWhileAimingIfAimOnly()
        {
            var aimOnly = _on.WithShooter(s => s.WithGyroAimOnly(true));

            Assert.That(ControlSettings.Default.IsGyroActive(true), Is.False);
            Assert.That(_on.IsGyroActive(false), Is.True);
            Assert.That(_on.IsGyroActive(true), Is.True);
            Assert.That(aimOnly.IsGyroActive(false), Is.False);
            Assert.That(aimOnly.IsGyroActive(true), Is.True);
        }

        [Test]
        public void AimOnlyKeepsTheSensorOnWhileNotAiming()
        {
            _look.Initialize(_pivot, _action);
            InputSystem.DisableDevice(_device);
            _look.Gyro = Gyro();
            _look.ControlSettings = _on.WithShooter(s => s.WithGyroAimOnly(true));
            _angularVelocity = new Vector3(0f, -1f, 0f);
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Gyro\] enabled the gyroscope"));

            _look.Aiming = false;
            var hip = _look.ReadGyroDegrees(0.1f);

            Assert.That(hip, Is.EqualTo(Vector2.zero));
            Assert.That(_device.enabled, Is.True, "the sensor stays on so the first frames of aiming have a reading");
            Assert.That(_look.Gyro.EnabledDevice, Is.True);
        }

        [Test]
        public void TheLookHasACodeDefaultForTheGyroSensitivity()
        {
            Assert.That(_look.GyroSensitivity, Is.EqualTo(FirstPersonLook.DefaultGyroSensitivity));
            Assert.That(_look.Gyro, Is.Not.Null);

            _look.GyroSensitivity = -1f;

            Assert.That(_look.GyroSensitivity, Is.Zero);
        }

        [Test]
        public void TheLookDoesNotLookUpTheGyroscopeWhenOff()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = Gyro();
            _look.ControlSettings = ControlSettings.Default;
            _angularVelocity = new Vector3(1f, 1f, 1f);

            Assert.That(_look.ReadGyroDegrees(0.5f), Is.EqualTo(Vector2.zero));
            Assert.That(_sourceCalls, Is.Zero);
        }

        [Test]
        public void TheLookTurnsByTheGyroWhenOn()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = Gyro();
            _look.ControlSettings = _on;
            _angularVelocity = new Vector3(0f, -0.5f, 0f);

            _look.Turn(Vector2.zero, false, _look.ReadGyroDegrees(0.5f));

            Assert.That(_look.Yaw, Is.EqualTo(0.5f * Mathf.Rad2Deg * 0.5f).Within(1e-3f), "turning the device right turns the view right");
        }

        [Test]
        public void TheLookTiltsUpByTheGyroAndTheInvertFlipsIt()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = Gyro();
            _angularVelocity = new Vector3(0.2f, 0f, 0f);
            var expected = 0.2f * Mathf.Rad2Deg * 0.5f;

            _look.ControlSettings = _on;
            _look.Turn(Vector2.zero, false, _look.ReadGyroDegrees(0.5f));
            Assert.That(_look.Pitch, Is.EqualTo(-expected).Within(1e-3f), "looking up is a negative pitch");

            _look.ControlSettings = _on.WithInvertGyroY(true);
            _look.Turn(Vector2.zero, false, _look.ReadGyroDegrees(0.5f));
            Assert.That(_look.Pitch, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void TheLookScalesTheGyroByItsSensitivityAndTheAdsMultiplierButNotTheAssist()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = Gyro();
            _look.ControlSettings = _on.WithGyroSensitivity(150);
            _look.GyroSensitivity = 2f;
            _look.SensitivityMultiplier = 0.5f;
            _look.AssistLookScale = 0.25f;
            _angularVelocity = new Vector3(0f, -1f, 0f);

            _look.Turn(Vector2.zero, false, _look.ReadGyroDegrees(0.1f));

            Assert.That(_look.EffectiveGyroSensitivity, Is.EqualTo(1f));
            Assert.That(_look.Yaw, Is.EqualTo(Mathf.Rad2Deg * 0.1f * 1.5f * 2f * 0.5f).Within(1e-3f));
        }

        [Test]
        public void TheLookAddsTheGyroToTheStick()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = Gyro();
            _look.ControlSettings = _on;
            _angularVelocity = new Vector3(0f, -0.1f, 0f);
            var gyroDegrees = _look.ReadGyroDegrees(0.5f);

            _look.Turn(new Vector2(3f, 0f), false, gyroDegrees);

            Assert.That(_look.Yaw, Is.EqualTo(3f + gyroDegrees.x).Within(1e-3f));
        }

        [Test]
        public void TheLookUsesTheGyroOnlyWhileAimingIfAimOnly()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = Gyro();
            _look.ControlSettings = _on.WithShooter(s => s.WithGyroAimOnly(true));
            _angularVelocity = new Vector3(0f, -1f, 0f);

            _look.Aiming = false;
            _look.Turn(Vector2.zero, false, _look.ReadGyroDegrees(0.1f));
            Assert.That(_look.Yaw, Is.EqualTo(0f).Within(1e-3f));

            _look.Aiming = true;
            _look.Turn(Vector2.zero, false, _look.ReadGyroDegrees(0.1f));
            Assert.That(_look.Yaw, Is.EqualTo(Mathf.Rad2Deg * 0.1f).Within(1e-3f));
        }

        [Test]
        public void TheLookWithoutAGyroscopeTurnsOnlyByTheStick()
        {
            _look.Initialize(_pivot, _action);
            _look.Gyro = new GyroLook(() => null, _ => throw new AssertionException("nothing to read"));
            _look.ControlSettings = _on;
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Gyro\] gyro look is on but no gyroscope is connected"));

            var gyroDegrees = _look.ReadGyroDegrees(0.5f);
            _look.Turn(new Vector2(3f, 0f), false, gyroDegrees);

            Assert.That(gyroDegrees, Is.EqualTo(Vector2.zero));
            Assert.That(_look.Yaw, Is.EqualTo(3f).Within(1e-3f));
        }

        [Test]
        public void TheLookRejectsAMissingGyroAndAnInfiniteGyroTurn()
        {
            _look.Initialize(_pivot, _action);

            Assert.Throws<ArgumentNullException>(() => _look.Gyro = null);
            Assert.Throws<ArgumentOutOfRangeException>(() => _look.Turn(Vector2.zero, false, new Vector2(float.PositiveInfinity, 0f)));
            Assert.That(_look.Yaw, Is.EqualTo(0f).Within(1e-3f));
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

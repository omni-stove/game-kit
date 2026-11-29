using GameKit.Core;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace GameKit.Runtime.Tests
{
    public sealed class InputDeviceKindsTests
    {
        [Test]
        public void KeyboardAndMouseAreKeyboardMouse()
        {
            AssertKind<Keyboard>(InputDeviceKind.KeyboardMouse);
            AssertKind<Mouse>(InputDeviceKind.KeyboardMouse);
            AssertKind<Pen>(InputDeviceKind.KeyboardMouse);
        }

        [Test]
        public void TouchscreenIsTouchEvenThoughItIsAPointer()
        {
            AssertKind<Touchscreen>(InputDeviceKind.Touch);
        }

        [Test]
        public void GamepadIsGamepad()
        {
            AssertKind<Gamepad>(InputDeviceKind.Gamepad);
        }

        [Test]
        public void AnOnScreenGamepadIsTouch()
        {
            var device = InputSystem.AddDevice<Gamepad>();
            try
            {
                Assert.That(InputDeviceKinds.IsOnScreen(device), Is.False);

                InputSystem.AddDeviceUsage(device, InputDeviceKinds.OnScreenUsage);

                Assert.That(InputDeviceKinds.IsOnScreen(device), Is.True);
                Assert.That(InputDeviceKinds.Of(device, InputDeviceKind.KeyboardMouse), Is.EqualTo(InputDeviceKind.Touch));
                Assert.That(InputDeviceKinds.Of(device, InputDeviceKind.Gamepad), Is.EqualTo(InputDeviceKind.Touch));
            }
            finally
            {
                InputSystem.RemoveDevice(device);
            }
        }

        [Test]
        public void TheOnScreenUsageIsFixed()
        {
            Assert.That(InputDeviceKinds.OnScreenUsage, Is.EqualTo("GameKitOnScreen"));
            Assert.That(InputDeviceKinds.IsOnScreen(null), Is.False);
        }

        [TestCase(InputDeviceKind.KeyboardMouse)]
        [TestCase(InputDeviceKind.Gamepad)]
        [TestCase(InputDeviceKind.Touch)]
        public void NoDeviceOrActionGivesTheFallback(InputDeviceKind fallback)
        {
            Assert.That(InputDeviceKinds.Of((InputDevice)null, fallback), Is.EqualTo(fallback));
            Assert.That(InputDeviceKinds.Of((InputAction)null, fallback), Is.EqualTo(fallback));
        }

        [TestCase(InputDeviceKind.KeyboardMouse)]
        [TestCase(InputDeviceKind.Gamepad)]
        [TestCase(InputDeviceKind.Touch)]
        public void IdleActionGivesTheFallback(InputDeviceKind fallback)
        {
            var action = new InputAction("Sprint", InputActionType.Button, "<Gamepad>/leftStickPress");
            try
            {
                Assert.That(action.activeControl, Is.Null);
                Assert.That(InputDeviceKinds.Of(action, fallback), Is.EqualTo(fallback));
            }
            finally
            {
                action.Dispose();
            }
        }

        private static void AssertKind<T>(InputDeviceKind expected)
            where T : InputDevice
        {
            // 両方の fallback で同じ結果になることで、fallback ではなく機器から決めたと分かる。
            var device = InputSystem.AddDevice<T>();
            try
            {
                Assert.That(InputDeviceKinds.Of(device, InputDeviceKind.KeyboardMouse), Is.EqualTo(expected));
                Assert.That(InputDeviceKinds.Of(device, InputDeviceKind.Gamepad), Is.EqualTo(expected));
            }
            finally
            {
                InputSystem.RemoveDevice(device);
            }
        }
    }
}

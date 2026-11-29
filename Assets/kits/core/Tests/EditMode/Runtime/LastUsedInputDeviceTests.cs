using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace GameKit.Runtime.Tests
{
    public sealed class LastUsedInputDeviceTests
    {
        private readonly List<InputDevice> _added = new List<InputDevice>();

        [TearDown]
        public void TearDown()
        {
            foreach (var device in _added)
            {
                InputSystem.RemoveDevice(device);
            }

            _added.Clear();
        }

        [Test]
        public void StartsOnTheGivenDevice()
        {
            Assert.That(new LastUsedInputDevice(InputDeviceKind.Gamepad).Current, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(new LastUsedInputDevice(InputDeviceKind.KeyboardMouse).Current, Is.EqualTo(InputDeviceKind.KeyboardMouse));
        }

        [Test]
        public void UsingAnotherDeviceTellsOnce()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);
            var told = new List<InputDeviceKind>();
            last.Changed += told.Add;
            var gamepad = Add<Gamepad>();

            Assert.That(last.Observe(gamepad), Is.True);
            Assert.That(last.Observe(gamepad), Is.False, "the same device again is no change");

            Assert.That(last.Current, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(told, Is.EqualTo(new[] { InputDeviceKind.Gamepad }));
        }

        [Test]
        public void GoingBackAndForthTellsEachChange()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);
            var told = new List<InputDeviceKind>();
            last.Changed += told.Add;
            var gamepad = Add<Gamepad>();
            var keyboard = Add<Keyboard>();
            var mouse = Add<Mouse>();

            last.Observe(gamepad);
            last.Observe(keyboard);
            last.Observe(mouse);
            last.Observe(gamepad);

            Assert.That(told, Is.EqualTo(new[] { InputDeviceKind.Gamepad, InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad }),
                "keyboard and mouse are one device, so moving between them tells nothing");
            Assert.That(last.Current, Is.EqualTo(InputDeviceKind.Gamepad));
        }

        [Test]
        public void TouchingTheScreenIsTouchNotMouse()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);
            var told = new List<InputDeviceKind>();
            last.Changed += told.Add;
            var touchscreen = Add<Touchscreen>();
            var mouse = Add<Mouse>();

            Assert.That(last.Observe(touchscreen), Is.True);
            Assert.That(last.Current, Is.EqualTo(InputDeviceKind.Touch));
            Assert.That(last.Observe(mouse), Is.True);

            Assert.That(told, Is.EqualTo(new[] { InputDeviceKind.Touch, InputDeviceKind.KeyboardMouse }));
        }

        [Test]
        public void AnOnScreenStickIsTouch()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.Gamepad);
            var onScreen = Add<Gamepad>();
            InputSystem.AddDeviceUsage(onScreen, InputDeviceKinds.OnScreenUsage);

            Assert.That(last.Observe(onScreen), Is.True);
            Assert.That(last.Current, Is.EqualTo(InputDeviceKind.Touch));
            Assert.That(last.Observe(Add<Gamepad>()), Is.True, "a real gamepad without the on-screen usage is the gamepad again");
            Assert.That(last.Current, Is.EqualTo(InputDeviceKind.Gamepad));
        }

        [Test]
        public void StartsOnTouch()
        {
            Assert.That(new LastUsedInputDevice(InputDeviceKind.Touch).Current, Is.EqualTo(InputDeviceKind.Touch));
        }

        [Test]
        public void TheStartingDeviceIsNoChange()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);
            var told = 0;
            last.Changed += _ => told++;

            Assert.That(last.Observe(Add<Keyboard>()), Is.False);
            Assert.That(told, Is.EqualTo(0));
        }

        [Test]
        public void NoDeviceOrAnIdleActionKeepsTheCurrentDevice()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.Gamepad);
            var told = 0;
            last.Changed += _ => told++;
            var action = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            try
            {
                Assert.That(last.Observe((InputDevice)null), Is.False);
                Assert.That(last.Observe((InputAction)null), Is.False);
                Assert.That(last.Observe(action), Is.False);
            }
            finally
            {
                action.Dispose();
            }

            Assert.That(last.Current, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(told, Is.EqualTo(0));
        }

        [Test]
        public void ListeningStopsOnDispose()
        {
            var last = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);

            last.Listen();
            last.Listen();
            Assert.That(last.IsListening, Is.True);

            last.Dispose();
            last.Dispose();
            Assert.That(last.IsListening, Is.False);
        }

        [Test]
        public void AnUnknownStartingDeviceIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => new LastUsedInputDevice((InputDeviceKind)9));

            Assert.That(e.ParamName, Is.EqualTo("initial"));
        }

        private T Add<T>()
            where T : InputDevice
        {
            var device = InputSystem.AddDevice<T>();
            _added.Add(device);
            return device;
        }
    }
}

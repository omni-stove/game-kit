using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ButtonGlyphSpecTests
    {
        private static readonly InputDeviceKind[] _keyboardFirst = { InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad };

        [Test]
        public void EachDeviceGetsItsOwnKey()
        {
            var spec = Spec(
                new ButtonGlyphEntry("Jump", InputDeviceKind.KeyboardMouse, "key.space"),
                new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, "pad.south"));

            var keyboard = spec.Find("Jump", InputDeviceKind.KeyboardMouse);
            var gamepad = spec.Find("Jump", InputDeviceKind.Gamepad);

            Assert.That(keyboard, Is.EqualTo(ButtonGlyphResult.Found("key.space", InputDeviceKind.KeyboardMouse, false)));
            Assert.That(gamepad, Is.EqualTo(ButtonGlyphResult.Found("pad.south", InputDeviceKind.Gamepad, false)));
            Assert.That(keyboard.Key, Is.Not.EqualTo(gamepad.Key));
        }

        [Test]
        public void ActionsAreLookedUpRegardlessOfCaseAsInputSystemDoes()
        {
            var spec = Spec(new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, "pad.south"));

            Assert.That(spec.Find(" jump ", InputDeviceKind.Gamepad).Key, Is.EqualTo("pad.south"));
            Assert.That(spec.TryGetKey("JUMP", InputDeviceKind.Gamepad, out var key), Is.True);
            Assert.That(key, Is.EqualTo("pad.south"));
        }

        [Test]
        public void AMissingDeviceFallsBackInTheGivenOrder()
        {
            var spec = new ButtonGlyphSpec(
                new[] { new ButtonGlyphEntry("Pause", InputDeviceKind.KeyboardMouse, "key.escape") },
                Array.Empty<ButtonGlyphPath>(),
                _keyboardFirst);

            var result = spec.Find("Pause", InputDeviceKind.Gamepad);

            Assert.That(result.IsFound, Is.True);
            Assert.That(result.Key, Is.EqualTo("key.escape"));
            Assert.That(result.Device, Is.EqualTo(InputDeviceKind.KeyboardMouse), "the key came from the keyboard entry");
            Assert.That(result.FellBack, Is.True);
        }

        [Test]
        public void ADeviceLeftOutOfTheOrderIsNeverFallenBackTo()
        {
            var spec = new ButtonGlyphSpec(
                new[] { new ButtonGlyphEntry("Pause", InputDeviceKind.KeyboardMouse, "key.escape") },
                Array.Empty<ButtonGlyphPath>(),
                new[] { InputDeviceKind.Gamepad });

            Assert.That(spec.Find("Pause", InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.NotFound));
            Assert.That(spec.Find("Pause", InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.escape"), "the asked device is looked up even when it is not in the order");
        }

        [Test]
        public void AnUnknownActionIsNotFound()
        {
            var spec = Spec(new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, "pad.south"));

            var result = spec.Find("Crouch", InputDeviceKind.Gamepad);

            Assert.That(result.IsFound, Is.False);
            Assert.That(result.Key, Is.Null);
            Assert.That(result, Is.EqualTo(ButtonGlyphResult.NotFound));
            Assert.That(spec.Find(null, InputDeviceKind.Gamepad).IsFound, Is.False);
            Assert.That(spec.Find("  ", InputDeviceKind.KeyboardMouse).IsFound, Is.False);
            Assert.That(ButtonGlyphSpec.Default.Find("Jump", InputDeviceKind.Gamepad).IsFound, Is.False, "the kit default holds no glyphs");
        }

        [Test]
        public void PathsAreLookedUpRegardlessOfCase()
        {
            var spec = new ButtonGlyphSpec(
                Array.Empty<ButtonGlyphEntry>(),
                new[] { new ButtonGlyphPath("<Gamepad>/buttonNorth", "pad.north") },
                _keyboardFirst);

            Assert.That(spec.TryGetPathKey("<gamepad>/BUTTONNORTH", out var key), Is.True);
            Assert.That(key, Is.EqualTo("pad.north"));
            Assert.That(spec.TryGetPathKey("<Gamepad>/buttonSouth", out _), Is.False);
            Assert.That(spec.TryGetPathKey(string.Empty, out _), Is.False);
        }

        [Test]
        public void TheDefaultOrderTriesKeyboardThenGamepad()
        {
            Assert.That(ButtonGlyphSpec.DefaultFallbackOrder, Is.EqualTo(_keyboardFirst));
            Assert.That(ButtonGlyphSpec.Default.FallbackOrder, Is.EqualTo(_keyboardFirst));
        }

        [Test]
        public void BadTablesAreRefused()
        {
            var twice = Assert.Throws<ArgumentException>(() => Spec(
                new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, "a"),
                new ButtonGlyphEntry("jump", InputDeviceKind.Gamepad, "b")));
            var samePath = Assert.Throws<ArgumentException>(() => new ButtonGlyphSpec(
                Array.Empty<ButtonGlyphEntry>(),
                new[] { new ButtonGlyphPath("<Gamepad>/start", "a"), new ButtonGlyphPath("<gamepad>/start", "b") },
                _keyboardFirst));
            var orderTwice = Assert.Throws<ArgumentException>(() => new ButtonGlyphSpec(
                Array.Empty<ButtonGlyphEntry>(), Array.Empty<ButtonGlyphPath>(), new[] { InputDeviceKind.Gamepad, InputDeviceKind.Gamepad }));
            var badDevice = Assert.Throws<ArgumentException>(() => new ButtonGlyphEntry("Jump", (InputDeviceKind)7, "a"));
            var noKey = Assert.Throws<ArgumentException>(() => new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, " "));

            Assert.That(twice.ParamName, Is.EqualTo("actions"));
            Assert.That(twice.Message, Does.Contain("'jump'"));
            Assert.That(samePath.ParamName, Is.EqualTo("paths"));
            Assert.That(orderTwice.ParamName, Is.EqualTo("fallbackOrder"));
            Assert.That(badDevice.ParamName, Is.EqualTo("device"));
            Assert.That(noKey.ParamName, Is.EqualTo("key"));
        }

        [Test]
        public void TheSameActionOnTwoDevicesIsNotATwice()
        {
            var spec = Spec(
                new ButtonGlyphEntry("Fire", InputDeviceKind.KeyboardMouse, "mouse.left"),
                new ButtonGlyphEntry("Fire", InputDeviceKind.Gamepad, "pad.rightTrigger"));

            Assert.That(spec.Actions.Count, Is.EqualTo(2));
        }

        private static ButtonGlyphSpec Spec(params ButtonGlyphEntry[] entries)
        {
            return new ButtonGlyphSpec(entries, Array.Empty<ButtonGlyphPath>(), _keyboardFirst);
        }
    }
}

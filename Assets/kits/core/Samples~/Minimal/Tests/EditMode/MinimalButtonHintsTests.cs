using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalButtonHintsTests
    {
        private string _key;
        private MinimalControls _controls;
        private LastUsedInputDevice _device;
        private MinimalButtonHints _hints;
        private StringTable _en;
        private StringTable _ja;

        [SetUp]
        public void SetUp()
        {
            _key = "GameKit.Minimal.Tests.Hints." + Guid.NewGuid().ToString("N");
            _controls = MinimalControls.Load(Resources.Load<TextAsset>(MinimalResources.InputActionsPath).text, _key);
            _device = new LastUsedInputDevice(InputDeviceKind.KeyboardMouse);
            var glyphs = Resources.Load<TextAsset>(MinimalResources.ButtonGlyphsPath);
            Assert.That(glyphs, Is.Not.Null, "Resources/" + MinimalResources.ButtonGlyphsPath + ".json");
            _hints = new MinimalButtonHints(ButtonGlyphJson.Parse(glyphs.text, glyphs.name), _controls, _device);
            _en = Table("en");
            _ja = Table("ja");
        }

        [TearDown]
        public void TearDown()
        {
            _hints?.Dispose();
            _device?.Dispose();
            _controls?.Dispose();
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheKeyboardHintsComeFromTheGlyphTable()
        {
            Assert.That(_hints.Device, Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(_hints.Display(_controls.Move, _en), Is.EqualTo("WASD"));
            Assert.That(_hints.Display(_controls.Jump, _en), Is.EqualTo("Space"));
            Assert.That(_hints.Display(_controls.Attack, _en), Is.EqualTo("J"));
            Assert.That(_hints.Display(_controls.Restart, _en), Is.EqualTo("Enter"));
            Assert.That(_hints.Display(_controls.Mute, _en), Is.EqualTo("M"));
        }

        [Test]
        public void TheGamepadHintsShowThePadButtonsInTheChosenLanguage()
        {
            Assert.That(_hints.Display(_controls.Move, _en, InputDeviceKind.Gamepad), Is.EqualTo("Left stick"));
            Assert.That(_hints.Display(_controls.Attack, _en, InputDeviceKind.Gamepad), Is.EqualTo("West button"));
            Assert.That(_hints.Display(_controls.Jump, _en, InputDeviceKind.Gamepad), Is.EqualTo("South button"));
            Assert.That(_hints.Display(_controls.Mute, _en, InputDeviceKind.Gamepad), Is.EqualTo("Right stick press"));
            Assert.That(_hints.Display(_controls.Attack, _ja, InputDeviceKind.Gamepad), Is.EqualTo("左ボタン"));
        }

        [Test]
        public void AnActionWithoutAPadButtonShowsTheKeyboardKeyOnThePad()
        {
            var result = _hints.Resolve(_controls.Rebind, InputDeviceKind.Gamepad, out var shown);

            Assert.That(result.IsFound, Is.True);
            Assert.That(result.FellBack, Is.True);
            Assert.That(shown, Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(_hints.Display(_controls.Rebind, _en, InputDeviceKind.Gamepad), Is.EqualTo("R"));
            Assert.That(MinimalButtonHints.HasBindingFor(_controls.Rebind, InputDeviceKind.Gamepad), Is.False);
            Assert.That(MinimalButtonHints.HasBindingFor(_controls.Move, InputDeviceKind.KeyboardMouse), Is.True, "the WASD parts count");
        }

        [Test]
        public void ARebindToAKeyInTheTableShowsTheNewKeyAfterTheChange()
        {
            Assert.That(_hints.Display(_controls.Attack, _en), Is.EqualTo("J"));
            var changes = 0;
            _hints.Changed += () => changes++;

            _controls.Attack.ApplyBindingOverride(MinimalControls.KeyboardBindingIndex(_controls.Attack), "<Keyboard>/space");
            Assert.That(_hints.Display(_controls.Attack, _en), Is.EqualTo("J"), "the cached hint stays until the bindings say they changed");

            _controls.Store.Save(_controls.Actions);
            _hints.Invalidate();

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(_hints.Display(_controls.Attack, _en), Is.EqualTo("Space"));
            Assert.That(_hints.Display(_controls.Attack, _en, InputDeviceKind.Gamepad), Is.EqualTo("West button"), "the pad binding is untouched");
        }

        [Test]
        public void ARebindToAKeyOutsideTheTableShowsTheBindingName()
        {
            _controls.Attack.ApplyBindingOverride(MinimalControls.KeyboardBindingIndex(_controls.Attack), "<Keyboard>/k");
            _controls.RestoreDefaultBindings();
            Assert.That(_hints.Display(_controls.Attack, _en), Is.EqualTo("J"), "resetting the bindings clears the cache");

            _controls.Attack.ApplyBindingOverride(MinimalControls.KeyboardBindingIndex(_controls.Attack), "<Keyboard>/k");
            _hints.Invalidate();

            var result = _hints.Resolve(_controls.Attack, InputDeviceKind.KeyboardMouse, out _);
            Assert.That(result.IsFound, Is.False, "the new key is not in the glyph table, so the old glyph is not shown");
            Assert.That(_hints.Display(_controls.Attack, _en), Is.EqualTo(_controls.DisplayOf(_controls.Attack, InputDeviceKind.KeyboardMouse)));
            Assert.That(_hints.Display(_controls.Attack, _en), Is.Not.EqualTo("J"));
        }

        [Test]
        public void AGlyphKeyWithoutTextShowsTheBindingNameAndWarnsOnce()
        {
            var spec = new ButtonGlyphSpec(
                Array.Empty<ButtonGlyphEntry>(),
                new[] { new ButtonGlyphPath("<Keyboard>/j", "minimal.glyph.missing") },
                ButtonGlyphSpec.DefaultFallbackOrder);
            using (var hints = new MinimalButtonHints(spec, _controls, _device))
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("minimal.glyph.missing"));

                Assert.That(hints.Display(_controls.Attack, _en), Is.EqualTo(_controls.DisplayOf(_controls.Attack, InputDeviceKind.KeyboardMouse)));
                Assert.That(hints.Display(_controls.Attack, _ja), Is.Not.Empty, "a new table looks again without a second warning");
            }

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RefusesMissingParts()
        {
            Assert.Throws<ArgumentNullException>(() => new MinimalButtonHints(null, _controls, _device));
            Assert.Throws<ArgumentNullException>(() => new MinimalButtonHints(ButtonGlyphSpec.Default, null, _device));
            Assert.Throws<ArgumentNullException>(() => new MinimalButtonHints(ButtonGlyphSpec.Default, _controls, null));
            Assert.Throws<ArgumentNullException>(() => _hints.Display(null, _en));
            Assert.Throws<ArgumentNullException>(() => _hints.Display(_controls.Attack, null));
        }

        private static StringTable Table(string code)
        {
            var tables = new List<StringTable>();
            foreach (var asset in Resources.LoadAll<TextAsset>(MinimalResources.LocalizationFolder + "/" + code))
            {
                Assert.That(StringTable.TryParse(asset.text, null, out var table, out var error), Is.True, asset.name + ": " + error);
                tables.Add(table);
            }

            return StringTable.Merge(tables);
        }
    }
}

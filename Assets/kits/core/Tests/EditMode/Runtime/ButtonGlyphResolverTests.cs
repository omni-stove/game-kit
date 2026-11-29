using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class ButtonGlyphResolverTests
    {
        private const string StoreKey = "GameKit.Tests.ButtonGlyphResolver.Overrides";

        private InputActionAsset _actions;
        private InputAction _jump;
        private ButtonGlyphResolver _resolver;

        [SetUp]
        public void SetUp()
        {
            _actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = _actions.AddActionMap("Player");
            _jump = map.AddAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            var move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            var interact = map.AddAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonWest");

            map.AddAction("Pause", InputActionType.Button).AddBinding("<Keyboard>/escape");

            _resolver = new ButtonGlyphResolver(new ButtonGlyphSpec(
                new[]
                {
                    new ButtonGlyphEntry("Jump", InputDeviceKind.KeyboardMouse, "key.space"),
                    new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, "pad.south"),
                    new ButtonGlyphEntry("Move", InputDeviceKind.KeyboardMouse, "key.wasd"),
                    new ButtonGlyphEntry("Move", InputDeviceKind.Gamepad, "pad.leftStick"),
                    new ButtonGlyphEntry("Pause", InputDeviceKind.KeyboardMouse, "key.escape"),
                    new ButtonGlyphEntry("Crouch", InputDeviceKind.Gamepad, "pad.east"),
                },
                new[]
                {
                    new ButtonGlyphPath("<Gamepad>/buttonNorth", "pad.north"),
                    new ButtonGlyphPath("<Gamepad>/buttonWest", "pad.west"),
                    new ButtonGlyphPath("<Keyboard>/e", "key.e"),
                    new ButtonGlyphPath("<Keyboard>/f", "key.f"),
                },
                ButtonGlyphSpec.DefaultFallbackOrder));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(StoreKey);
            if (_actions != null)
            {
                Object.DestroyImmediate(_actions);
            }
        }

        [Test]
        public void KeyboardAndGamepadGetDifferentKeys()
        {
            var keyboard = _resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse);
            var gamepad = _resolver.Resolve(_jump, InputDeviceKind.Gamepad);

            Assert.That(keyboard, Is.EqualTo(ButtonGlyphResult.Found("key.space", InputDeviceKind.KeyboardMouse, false)));
            Assert.That(gamepad, Is.EqualTo(ButtonGlyphResult.Found("pad.south", InputDeviceKind.Gamepad, false)));
        }

        [Test]
        public void TheActionIsFoundInTheAssetById()
        {
            Assert.That(_resolver.Resolve(_actions, "Jump", InputDeviceKind.Gamepad).Key, Is.EqualTo("pad.south"));
            Assert.That(_resolver.Resolve(_actions, "Player/Jump", InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.space"));
            Assert.That(_resolver.Resolve(_actions, " ", InputDeviceKind.Gamepad).IsFound, Is.False);
        }

        [Test]
        public void AnActionMissingFromTheAssetStillUsesTheTable()
        {
            var crouch = _resolver.Resolve(_actions, "Crouch", InputDeviceKind.Gamepad);
            var fellBack = _resolver.Resolve(_actions, "Crouch", InputDeviceKind.KeyboardMouse);
            var absent = _resolver.Resolve(_actions, "Sprint", InputDeviceKind.Gamepad);

            Assert.That(crouch, Is.EqualTo(ButtonGlyphResult.Found("pad.east", InputDeviceKind.Gamepad, false)));
            Assert.That(fellBack, Is.EqualTo(ButtonGlyphResult.Found("pad.east", InputDeviceKind.Gamepad, true)));
            Assert.That(absent, Is.EqualTo(ButtonGlyphResult.NotFound));
        }

        [Test]
        public void ARebindShowsTheKeyOfTheNewPath()
        {
            _jump.ApplyBindingOverride(1, "<Gamepad>/buttonNorth");

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.Found("pad.north", InputDeviceKind.Gamepad, false)));
            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.space"), "the keyboard binding is left as it was");
        }

        [Test]
        public void ARebindToTheSamePathUsesTheActionTable()
        {
            _jump.ApplyBindingOverride(0, "<keyboard>/Space");

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse), Is.EqualTo(ButtonGlyphResult.Found("key.space", InputDeviceKind.KeyboardMouse, false)));
        }

        [Test]
        public void OverridesSavedByTheStoreAreUsed()
        {
            var store = new InputBindingOverridesStore(StoreKey);
            _jump.ApplyBindingOverride(0, "<Keyboard>/f");
            store.Save(_actions);
            _actions.RemoveAllBindingOverrides();
            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.space"));

            Assert.That(store.Load(_actions), Is.True);

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.f"));
        }

        [Test]
        public void ARebindToAPathTheTableDoesNotKnowIsNotFound()
        {
            _jump.ApplyBindingOverride(1, "<Gamepad>/rightShoulder");

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.NotFound), "showing the old button would point at the wrong one");
        }

        [Test]
        public void ARebindToAnotherDeviceIsNotFoundOnTheOldDevice()
        {
            _jump.ApplyBindingOverride(0, "<Gamepad>/rightShoulder");

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse), Is.EqualTo(ButtonGlyphResult.NotFound), "the old keyboard key no longer works");
        }

        [Test]
        public void ARebindToAnotherDeviceShowsTheKeyOfTheNewPath()
        {
            _jump.ApplyBindingOverride(0, "<Gamepad>/buttonNorth");

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.KeyboardMouse), Is.EqualTo(ButtonGlyphResult.Found("pad.north", InputDeviceKind.KeyboardMouse, false)));
        }

        [Test]
        public void AnUnboundActionIsNotFound()
        {
            _jump.ApplyBindingOverride(1, string.Empty);

            Assert.That(_resolver.Resolve(_jump, InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.NotFound));
        }

        [Test]
        public void ACompositeUsesTheActionEntry()
        {
            var move = _actions.FindAction("Move");
            move.ApplyBindingOverride(1, "<Keyboard>/upArrow");

            Assert.That(_resolver.Resolve(move, InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.wasd"));
            Assert.That(_resolver.Resolve(move, InputDeviceKind.Gamepad).Key, Is.EqualTo("pad.leftStick"));
        }

        [Test]
        public void WithoutAnActionEntryTheDefaultPathIsLookedUp()
        {
            var interact = _actions.FindAction("Interact");

            Assert.That(_resolver.Resolve(interact, InputDeviceKind.KeyboardMouse), Is.EqualTo(ButtonGlyphResult.Found("key.e", InputDeviceKind.KeyboardMouse, false)));
            Assert.That(_resolver.Resolve(interact, InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.Found("pad.west", InputDeviceKind.Gamepad, false)));
        }

        [Test]
        public void ADeviceWithoutABindingOrEntryFallsBack()
        {
            var pause = _actions.FindAction("Pause");

            Assert.That(_resolver.Resolve(pause, InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.Found("key.escape", InputDeviceKind.KeyboardMouse, true)));
        }

        [TestCase("<Keyboard>/space", InputDeviceKind.KeyboardMouse)]
        [TestCase("<Mouse>/leftButton", InputDeviceKind.KeyboardMouse)]
        [TestCase("<Pointer>/press", InputDeviceKind.KeyboardMouse)]
        [TestCase("<Gamepad>/buttonSouth", InputDeviceKind.Gamepad)]
        [TestCase("<Touchscreen>/primaryTouch/tap", InputDeviceKind.Touch)]
        [TestCase("<Touchscreen>/position", InputDeviceKind.Touch)]
        public void APathNamesItsDevice(string path, InputDeviceKind expected)
        {
            Assert.That(ButtonGlyphResolver.TryDeviceOf(path, out var device), Is.True);
            Assert.That(device, Is.EqualTo(expected));
        }

        [Test]
        public void TouchGetsItsOwnGlyphFromTheActionTable()
        {
            var resolver = new ButtonGlyphResolver(new ButtonGlyphSpec(
                new[]
                {
                    new ButtonGlyphEntry("Jump", InputDeviceKind.Touch, "touch.jump"),
                    new ButtonGlyphEntry("Jump", InputDeviceKind.Gamepad, "pad.south"),
                },
                Array.Empty<ButtonGlyphPath>(),
                ButtonGlyphSpec.DefaultFallbackOrder));

            Assert.That(resolver.Resolve(_jump, InputDeviceKind.Touch), Is.EqualTo(ButtonGlyphResult.Found("touch.jump", InputDeviceKind.Touch, false)));
            Assert.That(resolver.Resolve(_jump, InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.Found("pad.south", InputDeviceKind.Gamepad, false)));
            Assert.That(resolver.Resolve(_actions, "Player/Jump", InputDeviceKind.Touch).Key, Is.EqualTo("touch.jump"));
        }

        [Test]
        public void TouchWithoutItsOwnGlyphFallsBackInTheOrder()
        {
            var result = _resolver.Resolve(_jump, InputDeviceKind.Touch);

            Assert.That(result, Is.EqualTo(ButtonGlyphResult.Found("key.space", InputDeviceKind.KeyboardMouse, true)));
        }

        [Test]
        public void ATouchscreenBindingFindsItsGlyphByPath()
        {
            var tap = _actions.FindActionMap("Player").AddAction("Tap", InputActionType.Button);
            tap.AddBinding("<Touchscreen>/primaryTouch/tap");
            tap.AddBinding("<Keyboard>/t");
            var resolver = new ButtonGlyphResolver(new ButtonGlyphSpec(
                Array.Empty<ButtonGlyphEntry>(),
                new[] { new ButtonGlyphPath("<Touchscreen>/primaryTouch/tap", "touch.tap"), new ButtonGlyphPath("<Keyboard>/t", "key.t") },
                ButtonGlyphSpec.DefaultFallbackOrder));

            Assert.That(resolver.Resolve(tap, InputDeviceKind.Touch), Is.EqualTo(ButtonGlyphResult.Found("touch.tap", InputDeviceKind.Touch, false)));
            Assert.That(resolver.Resolve(tap, InputDeviceKind.KeyboardMouse), Is.EqualTo(ButtonGlyphResult.Found("key.t", InputDeviceKind.KeyboardMouse, false)),
                "a touchscreen is a pointer, but its binding must not count as the keyboard and mouse one");
        }

        [TestCase("<Joystick>/trigger")]
        [TestCase("*/{Submit}")]
        [TestCase("")]
        [TestCase(null)]
        public void APathOfNoKnownDeviceNamesNone(string path)
        {
            Assert.That(ButtonGlyphResolver.TryDeviceOf(path, out _), Is.False);
        }

        [Test]
        public void ANullSpecOrActionIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new ButtonGlyphResolver(null));
            Assert.Throws<ArgumentNullException>(() => _resolver.Resolve((InputAction)null, InputDeviceKind.Gamepad));
            Assert.Throws<ArgumentNullException>(() => _resolver.Resolve(null, "Jump", InputDeviceKind.Gamepad));
        }

        [Test]
        public void TheContentJsonWinsOverResources()
        {
            var json = new TextAsset("{\"actions\": [{\"action\": \"Jump\", \"device\": \"gamepad\", \"key\": \"pad.south\"}]}") { name = "button-glyphs" };
            try
            {
                var read = 0;
                var spec = ButtonGlyphResolver.LoadSpec(json, _ =>
                {
                    read++;
                    return null;
                });

                Assert.That(spec.Find("Jump", InputDeviceKind.Gamepad).Key, Is.EqualTo("pad.south"));
                Assert.That(read, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(json);
            }
        }

        [Test]
        public void NoJsonGivesTheEmptyDefault()
        {
            string asked = null;

            var spec = ButtonGlyphResolver.LoadSpec(null, path =>
            {
                asked = path;
                return null;
            });

            Assert.That(asked, Is.EqualTo("Tuning/button-glyphs"));
            Assert.That(spec, Is.SameAs(ButtonGlyphSpec.Default));
        }

        [Test]
        public void UnreadableJsonWarnsAndGivesTheEmptyDefault()
        {
            var json = new TextAsset("{\"actions\": [{\"action\": \"Jump\", \"device\": \"wheel\", \"key\": \"k\"}]}") { name = "broken-glyphs" };
            try
            {
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] button glyphs 'broken-glyphs' could not be read .*wheel"));

                var spec = ButtonGlyphResolver.LoadSpec(json, _ => null);

                Assert.That(spec, Is.SameAs(ButtonGlyphSpec.Default));
            }
            finally
            {
                Object.DestroyImmediate(json);
            }
        }
    }
}

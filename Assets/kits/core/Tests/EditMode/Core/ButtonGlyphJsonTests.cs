using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ButtonGlyphJsonTests
    {
        private const string _source = "button-glyphs.json";

        private static readonly string[] _expectedItemNames = { "actions", "paths", "fallbackOrder" };
        private static readonly string[] _expectedActionItemNames = { "action", "device", "key" };
        private static readonly string[] _expectedPathItemNames = { "path", "key" };
        private static readonly InputDeviceKind[] _gamepadFirst = { InputDeviceKind.Gamepad, InputDeviceKind.KeyboardMouse };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = ButtonGlyphJson.Parse(
                "{\"actions\": ["
                + "{\"action\": \"Jump\", \"device\": \"keyboardMouse\", \"key\": \"key.space\"},"
                + " {\"action\": \"Jump\", \"device\": \"gamepad\", \"key\": \"pad.south\"},"
                + " {\"action\": \"Map\", \"device\": \"keyboardMouse\", \"key\": \"key.m\"}],"
                + " \"paths\": [{\"path\": \"<Gamepad>/buttonNorth\", \"key\": \"pad.north\"}],"
                + " \"fallbackOrder\": [\"gamepad\", \"keyboardMouse\"]}",
                _source);

            Assert.That(spec.Actions.Count, Is.EqualTo(3));
            Assert.That(spec.Find("Jump", InputDeviceKind.KeyboardMouse).Key, Is.EqualTo("key.space"));
            Assert.That(spec.Find("Jump", InputDeviceKind.Gamepad).Key, Is.EqualTo("pad.south"));
            Assert.That(spec.Find("Map", InputDeviceKind.Gamepad), Is.EqualTo(ButtonGlyphResult.Found("key.m", InputDeviceKind.KeyboardMouse, true)));
            Assert.That(spec.Paths.Count, Is.EqualTo(1));
            Assert.That(spec.TryGetPathKey("<Gamepad>/buttonNorth", out var north), Is.True);
            Assert.That(north, Is.EqualTo("pad.north"));
            Assert.That(spec.FallbackOrder, Is.EqualTo(_gamepadFirst));
        }

        [Test]
        public void ReadsTouchGlyphs()
        {
            var spec = ButtonGlyphJson.Parse(
                "{\"actions\": ["
                + "{\"action\": \"Jump\", \"device\": \"touch\", \"key\": \"touch.jump\"},"
                + " {\"action\": \"Jump\", \"device\": \"gamepad\", \"key\": \"pad.south\"}],"
                + " \"fallbackOrder\": [\"touch\", \"gamepad\"]}",
                _source);

            Assert.That(spec.Find("Jump", InputDeviceKind.Touch), Is.EqualTo(ButtonGlyphResult.Found("touch.jump", InputDeviceKind.Touch, false)));
            Assert.That(spec.FallbackOrder, Is.EqualTo(new[] { InputDeviceKind.Touch, InputDeviceKind.Gamepad }));
            Assert.That(ButtonGlyphSpec.DefaultFallbackOrder, Has.No.Member(InputDeviceKind.Touch));
        }

        [Test]
        public void LeftOutItemsKeepTheKitDefault()
        {
            var spec = ButtonGlyphJson.Parse("{}", _source);

            Assert.That(spec.Actions, Is.Empty);
            Assert.That(spec.Paths, Is.Empty);
            Assert.That(spec.FallbackOrder, Is.EqualTo(ButtonGlyphSpec.DefaultFallbackOrder));
        }

        [Test]
        public void AnEmptyOrderMeansNoFallback()
        {
            var spec = ButtonGlyphJson.Parse(
                "{\"actions\": [{\"action\": \"Pause\", \"device\": \"keyboardMouse\", \"key\": \"key.escape\"}], \"fallbackOrder\": []}",
                _source);

            Assert.That(spec.FallbackOrder, Is.Empty);
            Assert.That(spec.Find("Pause", InputDeviceKind.Gamepad).IsFound, Is.False);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(ButtonGlyphJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(ButtonGlyphJson.ActionItemNames, Is.EqualTo(_expectedActionItemNames));
            Assert.That(ButtonGlyphJson.PathItemNames, Is.EqualTo(_expectedPathItemNames));
            Assert.That(ButtonGlyphJson.ResourcePath, Is.EqualTo("Tuning/button-glyphs"));
        }

        [TestCase(InputDeviceKind.KeyboardMouse, "keyboardMouse")]
        [TestCase(InputDeviceKind.Gamepad, "gamepad")]
        [TestCase(InputDeviceKind.Touch, "touch")]
        public void DeviceNamesRoundTrip(InputDeviceKind device, string name)
        {
            Assert.That(ButtonGlyphJson.DeviceName(device), Is.EqualTo(name));
            Assert.That(ButtonGlyphJson.TryParseDevice(name, out var parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(device));
        }

        [TestCase("Gamepad")]
        [TestCase("KeyboardMouse")]
        [TestCase("keyboard")]
        [TestCase("Touch")]
        [TestCase("touchscreen")]
        [TestCase("")]
        [TestCase(null)]
        public void OnlyTheExactDeviceNamesAreRead(string name)
        {
            Assert.That(ButtonGlyphJson.TryParseDevice(name, out _), Is.False);
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var badDevice = Reject("{\"actions\": [{\"action\": \"Jump\", \"device\": \"joystick\", \"key\": \"k\"}]}");
            var noDevice = Reject("{\"actions\": [{\"action\": \"Jump\", \"key\": \"k\"}]}");
            var noKey = Reject("{\"actions\": [{\"action\": \"Jump\", \"device\": \"gamepad\", \"key\": \"\"}]}");
            var twice = Reject("{\"actions\": [{\"action\": \"Jump\", \"device\": \"gamepad\", \"key\": \"a\"},"
                + " {\"action\": \"jump\", \"device\": \"gamepad\", \"key\": \"b\"}]}");
            var samePath = Reject("{\"paths\": [{\"path\": \"<Gamepad>/start\", \"key\": \"a\"}, {\"path\": \"<Gamepad>/start\", \"key\": \"b\"}]}");
            var noPath = Reject("{\"paths\": [{\"key\": \"a\"}]}");
            var badOrder = Reject("{\"fallbackOrder\": [\"gamepad\", \"joystick\"]}");
            var orderTwice = Reject("{\"fallbackOrder\": [\"gamepad\", \"gamepad\"]}");
            var unknown = Reject("{\"actions\": [{\"action\": \"Jump\", \"device\": \"gamepad\", \"key\": \"k\", \"label\": \"Jump\"}]}");
            var unknownTop = Reject("{\"glyphs\": []}");
            var broken = Reject("{\"actions\": [");

            Assert.That(badDevice.Item, Is.EqualTo("actions[0].device"));
            Assert.That(badDevice.Message, Does.Contain("joystick"));
            Assert.That(noDevice.Item, Is.EqualTo("actions[0].device"));
            Assert.That(noKey.Item, Is.EqualTo("actions[0].key"));
            Assert.That(twice.Item, Is.EqualTo("actions"));
            Assert.That(twice.Message, Does.Contain("'jump'"));
            Assert.That(samePath.Item, Is.EqualTo("paths"));
            Assert.That(noPath.Item, Is.EqualTo("paths[0].path"));
            Assert.That(badOrder.Item, Is.EqualTo("fallbackOrder"));
            Assert.That(badOrder.Message, Does.Contain("joystick"));
            Assert.That(badDevice.Message, Does.Contain("'touch'"), "the refusal lists every device name");
            Assert.That(orderTwice.Item, Is.EqualTo("fallbackOrder"));
            Assert.That(unknown.Item, Is.EqualTo("actions[0].label"));
            Assert.That(unknownTop.Item, Is.EqualTo("glyphs"));
            Assert.That(broken.SourceName, Does.Contain(_source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => ButtonGlyphJson.Parse(json, _source));
        }
    }
}

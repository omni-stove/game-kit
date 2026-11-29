using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TouchControlsJsonTests
    {
        private const string _source = "touch-controls.json";

        private static readonly string[] _expectedItemNames = { "sticks", "buttons" };
        private static readonly string[] _expectedStickItemNames = { "id", "action", "x", "y", "radius", "deadzone", "controlPath" };
        private static readonly string[] _expectedButtonItemNames = { "id", "action", "x", "y", "radius", "controlPath" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = TouchControlsJson.Parse(
                "{\"sticks\": ["
                + "{\"id\": \"move\", \"action\": \"Player/Move\", \"x\": 0.2, \"y\": 0.3, \"radius\": 0.15, \"deadzone\": 0.25},"
                + " {\"id\": \"look\", \"action\": \"Look\", \"x\": 0.8, \"y\": 0.3, \"controlPath\": \"<Gamepad>/rightStick\"}],"
                + " \"buttons\": [{\"id\": \"fire\", \"action\": \"Attack\", \"x\": 0.9, \"y\": 0.5, \"radius\": 0.05}]}",
                _source);

            Assert.That(spec.Sticks.Count, Is.EqualTo(2));
            var move = spec.FindStick("move");
            Assert.That(move.Action, Is.EqualTo("Player/Move"));
            Assert.That(move.Area, Is.EqualTo(new TouchArea(0.2f, 0.3f, 0.15f)));
            Assert.That(move.Deadzone, Is.EqualTo(0.25f));
            Assert.That(move.ControlPath, Is.Null);

            var look = spec.FindStick("look");
            Assert.That(look.Area.Radius, Is.EqualTo(TouchStickSpec.DefaultRadius));
            Assert.That(look.Deadzone, Is.EqualTo(TouchStickSpec.DefaultDeadzone));
            Assert.That(look.ControlPath, Is.EqualTo("<Gamepad>/rightStick"));

            Assert.That(spec.Buttons.Count, Is.EqualTo(1));
            var fire = spec.FindButton("fire");
            Assert.That(fire.Action, Is.EqualTo("Attack"));
            Assert.That(fire.Area, Is.EqualTo(new TouchArea(0.9f, 0.5f, 0.05f)));
            Assert.That(spec.FindButton(TouchControlsSpec.DefaultButtonId), Is.Null, "a written list replaces the kit default");
        }

        [Test]
        public void LeftOutItemsKeepTheKitDefault()
        {
            var spec = TouchControlsJson.Parse("{}", _source);

            Assert.That(spec.Sticks, Is.EqualTo(TouchControlsSpec.DefaultSticks));
            Assert.That(spec.Buttons, Is.EqualTo(TouchControlsSpec.DefaultButtons));
        }

        [Test]
        public void AnEmptyListMeansNone()
        {
            var spec = TouchControlsJson.Parse("{\"sticks\": [], \"buttons\": []}", _source);

            Assert.That(spec.Sticks, Is.Empty);
            Assert.That(spec.Buttons, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(TouchControlsJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(TouchControlsJson.StickItemNames, Is.EqualTo(_expectedStickItemNames));
            Assert.That(TouchControlsJson.ButtonItemNames, Is.EqualTo(_expectedButtonItemNames));
            Assert.That(TouchControlsJson.ResourcePath, Is.EqualTo("Tuning/touch-controls"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noX = Reject("{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"y\": 0.3}]}");
            var outsideX = Reject("{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"x\": 1.5, \"y\": 0.3}]}");
            var textY = Reject("{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"x\": 0.2, \"y\": \"low\"}]}");
            var fullDeadzone = Reject("{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"x\": 0.2, \"y\": 0.3, \"deadzone\": 1}]}");
            var noAction = Reject("{\"sticks\": [{\"id\": \"move\", \"x\": 0.2, \"y\": 0.3}]}");
            var blankPath = Reject("{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"x\": 0.2, \"y\": 0.3, \"controlPath\": \" \"}]}");
            var twice = Reject("{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"x\": 0.2, \"y\": 0.3},"
                + " {\"id\": \"move\", \"action\": \"Look\", \"x\": 0.8, \"y\": 0.3}]}");
            var noRadius = Reject("{\"buttons\": [{\"id\": \"jump\", \"action\": \"Jump\", \"x\": 0.9, \"y\": 0.2, \"radius\": 0}]}");
            var buttonDeadzone = Reject("{\"buttons\": [{\"id\": \"jump\", \"action\": \"Jump\", \"x\": 0.9, \"y\": 0.2, \"deadzone\": 0.1}]}");
            var noId = Reject("{\"buttons\": [{\"action\": \"Jump\", \"x\": 0.9, \"y\": 0.2}]}");
            var unknownTop = Reject("{\"pads\": []}");
            var broken = Reject("{\"sticks\": [");

            Assert.That(noX.Item, Is.EqualTo("sticks[0].x"));
            Assert.That(outsideX.Item, Is.EqualTo("sticks[0].x"));
            Assert.That(textY.Item, Is.EqualTo("sticks[0].y"));
            Assert.That(fullDeadzone.Item, Is.EqualTo("sticks[0].deadzone"));
            Assert.That(noAction.Item, Is.EqualTo("sticks[0].action"));
            Assert.That(blankPath.Item, Is.EqualTo("sticks[0].controlPath"));
            Assert.That(twice.Item, Is.EqualTo("sticks"));
            Assert.That(twice.Message, Does.Contain("'move'"));
            Assert.That(noRadius.Item, Is.EqualTo("buttons[0].radius"));
            Assert.That(buttonDeadzone.Item, Is.EqualTo("buttons[0].deadzone"), "a button has no deadzone");
            Assert.That(noId.Item, Is.EqualTo("buttons[0].id"));
            Assert.That(unknownTop.Item, Is.EqualTo("pads"));
            Assert.That(broken.SourceName, Does.Contain(_source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => TouchControlsJson.Parse(json, _source));
        }
    }
}

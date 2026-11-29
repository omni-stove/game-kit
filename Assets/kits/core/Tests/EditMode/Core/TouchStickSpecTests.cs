using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TouchStickSpecTests
    {
        private const float _tolerance = 1e-5f;

        private static readonly TouchStickSpec _stick = new TouchStickSpec("move", "Move", 0.2f, 0.3f, 0.1f, 0.2f);

        [Test]
        public void InsideTheDeadzoneGivesNothing()
        {
            AssertOutput(_stick.Output(new Vector2(10f, 0f), 100f), 0f, 0f);
            AssertOutput(_stick.Output(new Vector2(0f, -20f), 100f), 0f, 0f);
            AssertOutput(_stick.Output(Vector2.Zero, 100f), 0f, 0f);
        }

        [Test]
        public void TheOutputGrowsFromTheDeadzoneEdge()
        {
            // (0.6 - 0.2) / (1 - 0.2) = 0.5
            AssertOutput(_stick.Output(new Vector2(60f, 0f), 100f), 0.5f, 0f);

            // 長さ 0.5 なら (0.5 - 0.2) / 0.8 = 0.375 を (0.6, 0.8) の向きに
            AssertOutput(_stick.Output(new Vector2(30f, 40f), 100f), 0.225f, 0.3f);

            // 縁のすぐ外では 0 に近い値から始まり、不感帯の縁で跳ばない
            Assert.That(_stick.Output(new Vector2(21f, 0f), 100f).X, Is.EqualTo(0.0125f).Within(_tolerance));
        }

        [Test]
        public void TheDeviceValueUndoesTheInputSystemDeadzone()
        {
            AssertOutput(TouchStickSpec.ToDeviceValue(Vector2.Zero, 0.125f, 0.925f), 0f, 0f);

            // 0.5 → 0.125 + 0.5 * 0.8 = 0.525
            AssertOutput(TouchStickSpec.ToDeviceValue(new Vector2(0.5f, 0f), 0.125f, 0.925f), 0.525f, 0f);
            AssertOutput(TouchStickSpec.ToDeviceValue(new Vector2(0f, -1f), 0.125f, 0.925f), 0f, -0.925f);

            // 設定の不感帯が違えば、その分だけ逆算する。0.5 → 0.2 + 0.5 * 0.6 = 0.5
            AssertOutput(TouchStickSpec.ToDeviceValue(new Vector2(0.5f, 0f), 0.2f, 0.8f), 0.5f, 0f);

            // 2 段のときは、割り当て (0.2, 0.8)、機器 (0.125, 0.925) の順に掛ける。0.5 → 0.5 → 0.125 + 0.5 * 0.8 = 0.525
            AssertOutput(TouchStickSpec.ToDeviceValue(TouchStickSpec.ToDeviceValue(new Vector2(0.5f, 0f), 0.2f, 0.8f), 0.125f, 0.925f), 0.5f * 0.8f + 0.125f, 0f);
        }

        [Test]
        public void TheEdgeAndBeyondGiveFullTilt()
        {
            AssertOutput(_stick.Output(new Vector2(0f, -100f), 100f), 0f, -1f);
            AssertOutput(_stick.Output(new Vector2(300f, 0f), 100f), 1f, 0f);
            AssertOutput(_stick.Output(new Vector2(-300f, 400f), 100f), -0.6f, 0.8f);
        }

        [Test]
        public void NoDeadzoneGivesTheOffsetAsIs()
        {
            var stick = new TouchStickSpec("look", "Look", 0.8f, 0.3f, deadzone: 0f);

            AssertOutput(stick.Output(new Vector2(50f, -25f), 100f), 0.5f, -0.25f);
        }

        [Test]
        public void ABrokenOffsetGivesNothingAndABadRadiusIsRefused()
        {
            AssertOutput(_stick.Output(new Vector2(float.NaN, 10f), 100f), 0f, 0f);
            AssertOutput(_stick.Output(new Vector2(float.PositiveInfinity, 0f), 100f), 0f, 0f);

            Assert.Throws<ArgumentOutOfRangeException>(() => _stick.Output(Vector2.One, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _stick.Output(Vector2.One, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => TouchStickSpec.KnobOffset(Vector2.One, -1f));
        }

        [Test]
        public void TheKnobStopsAtTheEdge()
        {
            AssertOutput(TouchStickSpec.KnobOffset(new Vector2(30f, 40f), 100f), 30f, 40f);
            AssertOutput(TouchStickSpec.KnobOffset(new Vector2(300f, 400f), 100f), 60f, 80f);
            AssertOutput(TouchStickSpec.KnobOffset(new Vector2(5f, 0f), 100f), 5f, 0f);
        }

        [Test]
        public void TheAreaScalesWithTheScreen()
        {
            var area = new TouchArea(0.25f, 0.5f, 0.1f);

            AssertOutput(area.CenterPixels(1920f, 1080f), 480f, 540f);
            Assert.That(area.RadiusPixels(1920f, 1080f), Is.EqualTo(108f).Within(_tolerance));
            Assert.That(area.RadiusPixels(1080f, 1920f), Is.EqualTo(108f).Within(_tolerance), "the radius follows the shorter side");
            Assert.That(area.Contains(new Vector2(580f, 540f), 1920f, 1080f), Is.True);
            Assert.That(area.Contains(new Vector2(480f, 650f), 1920f, 1080f), Is.False);
            Assert.That(area.Contains(new Vector2(float.NaN, 540f), 1920f, 1080f), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => area.CenterPixels(0f, 1080f));
        }

        [Test]
        public void TheKitDefaultsAreFixed()
        {
            Assert.That(TouchStickSpec.DefaultRadius, Is.EqualTo(0.12f));
            Assert.That(TouchStickSpec.DefaultDeadzone, Is.EqualTo(0.1f));
            Assert.That(TouchButtonSpec.DefaultRadius, Is.EqualTo(0.07f));
            Assert.That(TouchArea.MaxRadius, Is.EqualTo(0.5f));

            var stick = new TouchStickSpec("move", "Move", 0.1f, 0.1f);
            Assert.That(stick.Area.Radius, Is.EqualTo(TouchStickSpec.DefaultRadius));
            Assert.That(stick.Deadzone, Is.EqualTo(TouchStickSpec.DefaultDeadzone));
            Assert.That(stick.ControlPath, Is.Null);
        }

        [Test]
        public void TheDefaultLayoutHasAStickAndAButton()
        {
            var spec = TouchControlsSpec.Default;

            Assert.That(spec.Sticks.Count, Is.EqualTo(1));
            Assert.That(spec.FindStick(TouchControlsSpec.DefaultStickId).Action, Is.EqualTo("Move"));
            Assert.That(spec.Buttons.Count, Is.EqualTo(1));
            Assert.That(spec.FindButton(TouchControlsSpec.DefaultButtonId).Action, Is.EqualTo("Jump"));
            Assert.That(TouchControlsSpec.DefaultStickId, Is.EqualTo("move"));
            Assert.That(TouchControlsSpec.DefaultButtonId, Is.EqualTo("jump"));
            Assert.That(spec.FindStick(" move "), Is.Not.Null, "ids are trimmed like the spec trims them");
            Assert.That(spec.FindStick("Move"), Is.Null, "ids are matched exactly");
            Assert.That(spec.FindStick(null), Is.Null);
        }

        [TestCase(-0.01f, 0.5f, 0.1f, 0.1f, "x")]
        [TestCase(0.5f, 1.01f, 0.1f, 0.1f, "y")]
        [TestCase(0.5f, 0.5f, 0f, 0.1f, "radius")]
        [TestCase(0.5f, 0.5f, 0.51f, 0.1f, "radius")]
        [TestCase(0.5f, 0.5f, float.NaN, 0.1f, "radius")]
        [TestCase(0.5f, 0.5f, 0.1f, 1f, "deadzone")]
        [TestCase(0.5f, 0.5f, 0.1f, -0.1f, "deadzone")]
        [TestCase(0.5f, 0.5f, 0.1f, float.NaN, "deadzone")]
        public void BadNumbersNameTheirItem(float x, float y, float radius, float deadzone, string item)
        {
            var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => new TouchStickSpec("move", "Move", x, y, radius, deadzone));

            Assert.That(thrown.ParamName, Is.EqualTo(item));
        }

        [Test]
        public void BadTextNamesItsItem()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => new TouchStickSpec(" ", "Move", 0.5f, 0.5f)).ParamName, Is.EqualTo("id"));
            Assert.That(Assert.Throws<ArgumentException>(() => new TouchButtonSpec("jump", "", 0.5f, 0.5f)).ParamName, Is.EqualTo("action"));
            Assert.That(Assert.Throws<ArgumentException>(() => new TouchButtonSpec("jump", "Jump", 0.5f, 0.5f, controlPath: "  ")).ParamName, Is.EqualTo("controlPath"));
            Assert.That(new TouchStickSpec("look", "Look", 0.5f, 0.5f, controlPath: " <Gamepad>/rightStick ").ControlPath, Is.EqualTo("<Gamepad>/rightStick"));
        }

        [Test]
        public void TheSameIdTwiceIsRefused()
        {
            var sticks = new[] { new TouchStickSpec("move", "Move", 0.2f, 0.2f), new TouchStickSpec("move", "Look", 0.8f, 0.2f) };
            var thrown = Assert.Throws<ArgumentException>(() => new TouchControlsSpec(sticks, Array.Empty<TouchButtonSpec>()));

            Assert.That(thrown.ParamName, Is.EqualTo("sticks"));
            Assert.Throws<ArgumentNullException>(() => new TouchControlsSpec(null, Array.Empty<TouchButtonSpec>()));
            Assert.Throws<ArgumentNullException>(() => new TouchControlsSpec(Array.Empty<TouchStickSpec>(), null));
        }

        private static void AssertOutput(Vector2 actual, float x, float y)
        {
            Assert.That(actual.X, Is.EqualTo(x).Within(_tolerance));
            Assert.That(actual.Y, Is.EqualTo(y).Within(_tolerance));
        }
    }
}

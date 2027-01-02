using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ScreenSafeAreaTests
    {
        [Test]
        public void AScreenWithoutANotchHasNoInsets()
        {
            var area = ScreenSafeArea.Of(1920f, 1080f, 0f, 0f, 1920f, 1080f);

            Assert.That(area.HasInsets, Is.False);
            Assert.That(area, Is.EqualTo(ScreenSafeArea.Full(1920f, 1080f)));
            Assert.That(area.InnerWidth, Is.EqualTo(1920f));
            Assert.That(area.InnerHeight, Is.EqualTo(1080f));
            Assert.That(area.AnchorMinX, Is.EqualTo(0f));
            Assert.That(area.AnchorMaxY, Is.EqualTo(1f));
        }

        [Test]
        public void ALandscapeNotchOnTheLeftAndAHomeBarBelowBecomeInsets()
        {
            // 2532x1170 の横向きで、左にノッチ (132px)、右に角の丸み (132px)、下にホームバー (63px) がある機種。
            var area = ScreenSafeArea.Of(2532f, 1170f, 132f, 63f, 2268f, 1107f);

            Assert.That(area.HasInsets, Is.True);
            Assert.That(area.Left, Is.EqualTo(132f));
            Assert.That(area.Right, Is.EqualTo(132f));
            Assert.That(area.Bottom, Is.EqualTo(63f));
            Assert.That(area.Top, Is.EqualTo(0f));
            Assert.That(area.InnerWidth, Is.EqualTo(2268f));
            Assert.That(area.InnerHeight, Is.EqualTo(1107f));
        }

        [Test]
        public void TurningTheScreenOverMovesTheNotchToTheOtherSide()
        {
            var left = ScreenSafeArea.Of(2532f, 1170f, 132f, 63f, 2268f, 1107f);
            var right = ScreenSafeArea.Of(2532f, 1170f, 132f, 63f, 2200f, 1107f);

            Assert.That(right, Is.Not.EqualTo(left));
            Assert.That(right.Right, Is.EqualTo(200f));
        }

        [Test]
        public void TheAnchorsAreTheInsetsAsFractionsOfTheScreen()
        {
            var area = ScreenSafeArea.Of(1000f, 500f, 100f, 50f, 800f, 400f);

            Assert.That(area.AnchorMinX, Is.EqualTo(0.1f).Within(1e-6f));
            Assert.That(area.AnchorMinY, Is.EqualTo(0.1f).Within(1e-6f));
            Assert.That(area.AnchorMaxX, Is.EqualTo(0.9f).Within(1e-6f));
            Assert.That(area.AnchorMaxY, Is.EqualTo(0.9f).Within(1e-6f));
        }

        [Test]
        public void ASafeAreaPastTheScreenIsCutToTheScreen()
        {
            var area = ScreenSafeArea.Of(1000f, 500f, -20f, -10f, 1100f, 600f);

            Assert.That(area.HasInsets, Is.False);
            Assert.That(area.InnerWidth, Is.EqualTo(1000f));
            Assert.That(area.InnerHeight, Is.EqualTo(500f));
        }

        [TestCase(float.NaN, 0f, 800f, 400f)]
        [TestCase(0f, 0f, 0f, 400f)]
        [TestCase(0f, 0f, 800f, -1f)]
        [TestCase(0f, 0f, float.PositiveInfinity, 400f)]
        [TestCase(900f, 0f, 100f, 400f)]
        public void AnUnreadableSafeAreaLeavesTheWholeScreen(float x, float y, float width, float height)
        {
            var area = ScreenSafeArea.Of(800f, 400f, x, y, width, height);

            Assert.That(area, Is.EqualTo(ScreenSafeArea.Full(800f, 400f)));
        }

        [TestCase(0f, 0f)]
        [TestCase(-5f, 100f)]
        [TestCase(float.NaN, 100f)]
        public void AScreenWithNoSizeHasNoRoom(float width, float height)
        {
            var area = ScreenSafeArea.Of(width, height, 0f, 0f, 10f, 10f);

            Assert.That(area.InnerWidth, Is.EqualTo(0f));
            Assert.That(area.HasInsets, Is.False);
            Assert.That(area.AnchorMinX, Is.EqualTo(0f));
            Assert.That(area.AnchorMaxX, Is.EqualTo(1f));
        }

        [Test]
        public void PointsMoveBetweenTheScreenAndTheInnerArea()
        {
            var area = ScreenSafeArea.Of(1000f, 500f, 100f, 50f, 800f, 400f);

            Assert.That(area.ToInner(new Vector2(100f, 50f)), Is.EqualTo(Vector2.Zero));
            Assert.That(area.ToScreen(new Vector2(10f, 20f)), Is.EqualTo(new Vector2(110f, 70f)));
            Assert.That(area.ToScreen(area.ToInner(new Vector2(321f, 123f))), Is.EqualTo(new Vector2(321f, 123f)));
        }
    }
}

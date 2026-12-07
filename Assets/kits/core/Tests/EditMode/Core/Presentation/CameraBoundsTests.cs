using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraBoundsTests
    {
        [Test]
        public void TheCenterFollowsTheFocusAndStopsAtTheEdges()
        {
            Assert.That(CameraBounds.Center(1f, 0f, 20f, 4f), Is.EqualTo(4f), "stops at the left edge");
            Assert.That(CameraBounds.Center(10f, 0f, 20f, 4f), Is.EqualTo(10f), "follows in the middle");
            Assert.That(CameraBounds.Center(19f, 0f, 20f, 4f), Is.EqualTo(16f), "stops at the right edge");
        }

        [Test]
        public void ARoomNarrowerThanTheViewIsHeldAtItsMiddle()
        {
            Assert.That(CameraBounds.Center(1f, 0f, 6f, 4f), Is.EqualTo(3f));
            Assert.That(CameraBounds.Center(100f, 10f, 18f, 4f), Is.EqualTo(14f), "exactly as wide as the view");
            Assert.That(CameraBounds.Center(-5f, 2f, 2f, 0f), Is.EqualTo(2f), "an empty room");
        }

        [Test]
        public void ARoomAwayFromTheOriginStopsAtItsOwnEdges()
        {
            Assert.That(CameraBounds.Center(-100f, 30f, 60f, 5f), Is.EqualTo(35f));
            Assert.That(CameraBounds.Center(100f, 30f, 60f, 5f), Is.EqualTo(55f));
        }

        [Test]
        public void AFocusThatCannotBeReadIsHeldAtTheMiddle()
        {
            Assert.That(CameraBounds.Center(float.NaN, 0f, 20f, 4f), Is.EqualTo(10f));
            Assert.That(CameraBounds.Center(float.PositiveInfinity, 0f, 20f, 4f), Is.EqualTo(16f));
        }

        [Test]
        public void EachAxisIsHeldOnItsOwn()
        {
            var center = CameraBounds.Center(new Vector2(2f, 10f), Vector2.Zero, new Vector2(30f, 8f), new Vector2(8f, 5f));

            Assert.That(center.X, Is.EqualTo(8f), "a long room stops the view at its left end");
            Assert.That(center.Y, Is.EqualTo(4f), "a short room keeps the view at its middle");
        }

        [Test]
        public void RefusesARoomOrAViewItCannotFrame()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraBounds.Center(0f, 10f, 0f, 4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraBounds.Center(0f, float.NaN, 10f, 4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraBounds.Center(0f, 0f, float.PositiveInfinity, 4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraBounds.Center(0f, 0f, 10f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraBounds.Center(0f, 0f, 10f, float.NaN));
        }
    }
}

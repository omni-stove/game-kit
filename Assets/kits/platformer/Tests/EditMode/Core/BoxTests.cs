using System;
using System.Numerics;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class BoxTests
    {
        [Test]
        public void TheEdgesFollowFromTheCornerAndTheSize()
        {
            var box = new Box(1f, 2f, 0.5f, 1.5f);

            Assert.That(box.Right, Is.EqualTo(1.5f));
            Assert.That(box.Top, Is.EqualTo(3.5f));
            Assert.That(box.Center, Is.EqualTo(new Vector2(1.25f, 2.75f)));
        }

        [Test]
        public void FromFeetCentersTheBoxOverTheFeet()
        {
            var box = Box.FromFeet(new Vector2(3f, 1f), 1f, 2f);

            Assert.That(box.Left, Is.EqualTo(2.5f));
            Assert.That(box.Bottom, Is.EqualTo(1f));
            Assert.That(box.Width, Is.EqualTo(1f));
            Assert.That(box.Height, Is.EqualTo(2f));
        }

        [Test]
        public void MovedAndAtKeepTheSize()
        {
            var box = new Box(0f, 0f, 1f, 2f);

            var moved = box.Moved(0.5f, -1f);
            var placed = box.At(4f, 5f);

            Assert.That(moved.Left, Is.EqualTo(0.5f));
            Assert.That(moved.Bottom, Is.EqualTo(-1f));
            Assert.That(placed.Left, Is.EqualTo(4f));
            Assert.That(placed.Bottom, Is.EqualTo(5f));
            Assert.That(placed.Width, Is.EqualTo(1f));
            Assert.That(placed.Height, Is.EqualTo(2f));
        }

        [TestCase(float.NaN, 0f, 1f, 1f)]
        [TestCase(0f, float.PositiveInfinity, 1f, 1f)]
        [TestCase(0f, 0f, 0f, 1f)]
        [TestCase(0f, 0f, 1f, -1f)]
        public void ABoxThatIsNotFiniteOrHasNoSizeIsRefused(float left, float bottom, float width, float height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Box(left, bottom, width, height));
        }

        [TestCase(0.5f, 0.5f, true)]
        [TestCase(1f, 0f, false)]
        [TestCase(0f, 1f, false)]
        [TestCase(-0.99f, 0f, true)]
        [TestCase(3f, 3f, false)]
        public void BoxesOverlapOnlyWhenTheirInsidesMeet(float left, float bottom, bool expected)
        {
            var box = new Box(0f, 0f, 1f, 1f);
            var other = new Box(left, bottom, 1f, 1f);

            Assert.That(box.Overlaps(other), Is.EqualTo(expected));
            Assert.That(other.Overlaps(box), Is.EqualTo(expected));
        }
    }
}

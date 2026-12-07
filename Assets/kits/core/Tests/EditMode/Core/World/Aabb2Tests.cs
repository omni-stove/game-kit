using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class Aabb2Tests
    {
        [Test]
        public void TheEdgesFollowFromTheCornerAndTheSize()
        {
            var box = new Aabb2(1f, 2f, 0.5f, 1.5f);

            Assert.That(box.Right, Is.EqualTo(1.5f));
            Assert.That(box.Top, Is.EqualTo(3.5f));
            Assert.That(box.Center, Is.EqualTo(new Vector2(1.25f, 2.75f)));
            Assert.That(box.Feet, Is.EqualTo(new Vector2(1.25f, 2f)));
        }

        [Test]
        public void FromFeetCentersTheBoxOverTheFeet()
        {
            var box = Aabb2.FromFeet(new Vector2(3f, 1f), 1f, 2f);

            Assert.That(box.Left, Is.EqualTo(2.5f));
            Assert.That(box.Bottom, Is.EqualTo(1f));
            Assert.That(box.Width, Is.EqualTo(1f));
            Assert.That(box.Height, Is.EqualTo(2f));
            Assert.That(box.Feet, Is.EqualTo(new Vector2(3f, 1f)));
        }

        [Test]
        public void MovedAndAtKeepTheSize()
        {
            var box = new Aabb2(0f, 0f, 1f, 2f);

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
        [TestCase(0f, 0f, float.PositiveInfinity, 1f)]
        [TestCase(0f, 0f, 1f, float.NaN)]
        public void ABoxThatIsNotFiniteOrHasNoSizeIsRefused(float left, float bottom, float width, float height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Aabb2(left, bottom, width, height));
        }

        [TestCase(0.5f, 0.5f, true)]
        [TestCase(1f, 0f, false)]
        [TestCase(0f, 1f, false)]
        [TestCase(-0.99f, 0f, true)]
        [TestCase(3f, 3f, false)]
        public void BoxesOverlapOnlyWhenTheirInsidesMeet(float left, float bottom, bool expected)
        {
            var box = new Aabb2(0f, 0f, 1f, 1f);
            var other = new Aabb2(left, bottom, 1f, 1f);

            Assert.That(box.Overlaps(other), Is.EqualTo(expected));
            Assert.That(other.Overlaps(box), Is.EqualTo(expected));
        }
    }
}

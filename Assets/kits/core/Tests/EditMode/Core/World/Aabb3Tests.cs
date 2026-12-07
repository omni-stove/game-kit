using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class Aabb3Tests
    {
        [Test]
        public void TheSizeCenterAndFeetFollowFromTheCorners()
        {
            var box = new Aabb3(new Vector3(1f, 2f, 3f), new Vector3(3f, 6f, 4f));

            Assert.That(box.Size, Is.EqualTo(new Vector3(2f, 4f, 1f)));
            Assert.That(box.HalfExtents, Is.EqualTo(new Vector3(1f, 2f, 0.5f)));
            Assert.That(box.Center, Is.EqualTo(new Vector3(2f, 4f, 3.5f)));
            Assert.That(box.Feet, Is.EqualTo(new Vector3(2f, 2f, 3.5f)));
        }

        [Test]
        public void FromCenterSpreadsHalfTheSizeEachWay()
        {
            var box = Aabb3.FromCenter(new Vector3(1f, 1f, 1f), new Vector3(2f, 4f, 6f));

            Assert.That(box.Min, Is.EqualTo(new Vector3(0f, -1f, -2f)));
            Assert.That(box.Max, Is.EqualTo(new Vector3(2f, 3f, 4f)));
        }

        [Test]
        public void FromFeetStandsTheBoxOnTheFeet()
        {
            var box = Aabb3.FromFeet(new Vector3(1f, 2f, 3f), 0.5f, 2f);

            Assert.That(box.Min, Is.EqualTo(new Vector3(0.5f, 2f, 2.5f)));
            Assert.That(box.Max, Is.EqualTo(new Vector3(1.5f, 4f, 3.5f)));
            Assert.That(box.Center, Is.EqualTo(new Vector3(1f, 3f, 3f)));
            Assert.That(box.Feet, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void MovedKeepsTheSize()
        {
            var box = new Aabb3(Vector3.Zero, new Vector3(1f, 2f, 3f));

            var moved = box.Moved(new Vector3(1f, -1f, 0.5f));

            Assert.That(moved.Min, Is.EqualTo(new Vector3(1f, -1f, 0.5f)));
            Assert.That(moved.Max, Is.EqualTo(new Vector3(2f, 1f, 3.5f)));
        }

        [Test]
        public void ABoxWithoutSizeOnSomeAxisIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Aabb3(Vector3.Zero, new Vector3(1f, 0f, 1f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Aabb3(Vector3.Zero, new Vector3(-1f, 1f, 1f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = Aabb3.FromCenter(Vector3.Zero, new Vector3(1f, 1f, 0f)));
        }

        [Test]
        public void ABoxThatIsNotFiniteIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Aabb3(new Vector3(float.NaN, 0f, 0f), Vector3.One));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Aabb3(Vector3.Zero, new Vector3(1f, float.PositiveInfinity, 1f)));
            var box = new Aabb3(Vector3.Zero, Vector3.One);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = box.Moved(new Vector3(0f, 0f, float.NaN)));
        }

        [TestCase(1f, 0f, 0f, false)]
        [TestCase(0f, 1f, 0f, false)]
        [TestCase(0f, 0f, -1f, false)]
        [TestCase(0.5f, 0.5f, 0.5f, true)]
        [TestCase(-0.99f, 0f, 0f, true)]
        [TestCase(3f, 3f, 3f, false)]
        public void BoxesOverlapOnlyWhenTheirInsidesMeet(float x, float y, float z, bool expected)
        {
            var box = new Aabb3(Vector3.Zero, Vector3.One);
            var other = box.Moved(new Vector3(x, y, z));

            Assert.That(box.Overlaps(other), Is.EqualTo(expected));
            Assert.That(other.Overlaps(box), Is.EqualTo(expected));
        }

        [Test]
        public void TouchingFacesOverlapForTheSharedCheckButNotForTheBox()
        {
            var box = new Aabb3(Vector3.Zero, Vector3.One);
            var beside = box.Moved(new Vector3(1f, 0f, 0f));

            Assert.That(box.Overlaps(beside), Is.False);
            Assert.That(WorldGeometry.AabbOverlap(box.Min, box.Max, beside.Min, beside.Max), Is.True);
        }
    }
}

using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WorldGeometryHorizontalTests
    {
        private const float _tolerance = 1e-6f;

        [Test]
        public void FlatDropsTheHeight()
        {
            Assert.That(WorldGeometry.Flat(new Vector3(1f, 2f, -3f)), Is.EqualTo(new Vector3(1f, 0f, -3f)));
        }

        [Test]
        public void HorizontalDistanceIgnoresTheHeight()
        {
            Assert.That(WorldGeometry.HorizontalDistance(new Vector3(0f, 5f, 0f), new Vector3(3f, -2f, 4f)), Is.EqualTo(5f));
            Assert.That(WorldGeometry.HorizontalDistance(new Vector3(1f, 0f, 1f), new Vector3(1f, 9f, 1f)), Is.Zero);
        }

        [Test]
        public void TryHorizontalDirectionReturnsAUnitVectorOnTheGround()
        {
            Assert.That(WorldGeometry.TryHorizontalDirection(new Vector3(3f, 7f, 4f), out var direction), Is.True);

            Assert.That(direction.X, Is.EqualTo(0.6f).Within(_tolerance));
            Assert.That(direction.Y, Is.Zero);
            Assert.That(direction.Z, Is.EqualTo(0.8f).Within(_tolerance));
        }

        [Test]
        public void TryHorizontalDirectionDecidesNothingForAStraightUpVector()
        {
            Assert.That(WorldGeometry.TryHorizontalDirection(new Vector3(0f, 5f, 0f), out var direction), Is.False);
            Assert.That(direction, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void TryHorizontalDirectionDecidesNothingForATinyVector()
        {
            Assert.That(WorldGeometry.TryHorizontalDirection(new Vector3(1e-5f, 0f, 0f), out var direction), Is.False);
            Assert.That(direction, Is.EqualTo(Vector3.Zero));
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 0f)]
        [TestCase(0f, float.NegativeInfinity)]
        public void TryHorizontalDirectionDecidesNothingForANonFiniteVector(float x, float z)
        {
            Assert.That(WorldGeometry.TryHorizontalDirection(new Vector3(x, 0f, z), out var direction), Is.False);
            Assert.That(direction, Is.EqualTo(Vector3.Zero));
        }
    }
}

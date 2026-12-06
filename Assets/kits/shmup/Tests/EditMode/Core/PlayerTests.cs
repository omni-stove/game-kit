using System;
using System.Numerics;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class PlayerTests
    {
        private const float _tolerance = 1e-5f;

        [TestCase(1f, 0f, 1f, 0f)]
        [TestCase(0f, -1f, 0f, -1f)]
        [TestCase(1f, 0.3f, 1f, 0f)]
        [TestCase(0.3f, 1f, 0f, 1f)]
        [TestCase(-0.5f, -0.5f, -0.70710678f, -0.70710678f)]
        [TestCase(0.9f, 0.5f, 0.70710678f, 0.70710678f)]
        public void TheStickIsSnappedToEightDirectionsAtFullLength(float x, float y, float expectedX, float expectedY)
        {
            var direction = Player.Direction(new Vector2(x, y), 0.2f);

            Assert.That(direction.X, Is.EqualTo(expectedX).Within(_tolerance));
            Assert.That(direction.Y, Is.EqualTo(expectedY).Within(_tolerance));
        }

        [Test]
        public void AStickInsideTheDeadZoneDoesNotMove()
        {
            Assert.That(Player.Direction(new Vector2(0.1f, 0.1f), 0.2f), Is.EqualTo(Vector2.Zero));
            Assert.That(Player.Direction(Vector2.Zero, 0f), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void AStraightDirectionHasNoSidewaysDrift()
        {
            var up = Player.Direction(new Vector2(0f, 1f), 0.2f);

            Assert.That(up.X, Is.Zero);
            Assert.That(up.Y, Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void TheDiagonalIsAsFastAsAStraightLine()
        {
            Assert.That(Player.Direction(new Vector2(1f, -1f), 0.2f).Length(), Is.EqualTo(1f).Within(_tolerance));
            Assert.That(MathF.Abs(Player.Direction(new Vector2(-1f, 1f), 0.2f).X), Is.EqualTo(MathF.Sqrt(0.5f)).Within(_tolerance));
        }
    }
}

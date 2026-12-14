using System;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class AnglesTests
    {
        [TestCase(0f, 0f)]
        [TestCase(90f, 90f)]
        [TestCase(180f, 180f)]
        [TestCase(-180f, 180f)]
        [TestCase(190f, -170f)]
        [TestCase(-190f, 170f)]
        [TestCase(360f, 0f)]
        [TestCase(540f, 180f)]
        [TestCase(-540f, 180f)]
        [TestCase(720f, 0f)]
        [TestCase(-450f, -90f)]
        [TestCase(-179.5f, -179.5f)]
        public void WrapDegreesKeepsTheAngleWithinAHalfTurnEachWay(float degrees, float expected)
        {
            Assert.That(Angles.WrapDegrees(degrees), Is.EqualTo(expected).Within(1e-3f));
        }

        [Test]
        public void WrapDegreesKeepsATinyNegativeAngleNegative()
        {
            Assert.That(Angles.WrapDegrees(-1e-6f), Is.EqualTo(-1e-6f));
        }

        [TestCase(0f, 0f)]
        [TestCase(4f, 4f - (2f * MathF.PI))]
        [TestCase(-4f, -4f + (2f * MathF.PI))]
        [TestCase(MathF.PI, MathF.PI)]
        [TestCase(-MathF.PI, MathF.PI)]
        [TestCase(7f, 7f - (2f * MathF.PI))]
        public void WrapRadiansKeepsTheAngleWithinAHalfTurnEachWay(float radians, float expected)
        {
            Assert.That(Angles.WrapRadians(radians), Is.EqualTo(expected).Within(1e-5f));
        }

        [TestCase(0f, 0f)]
        [TestCase(90f, 90f)]
        [TestCase(360f, 0f)]
        [TestCase(-90f, 270f)]
        [TestCase(450f, 90f)]
        [TestCase(-720f, 0f)]
        public void PositiveDegreesKeepsTheAngleWithinOneTurn(float degrees, float expected)
        {
            Assert.That(Angles.PositiveDegrees(degrees), Is.EqualTo(expected).Within(1e-3f));
        }

        [Test]
        public void PositiveDegreesNeverReturnsAFullTurn()
        {
            var wrapped = Angles.PositiveDegrees(-1e-6f);

            Assert.That(wrapped, Is.GreaterThanOrEqualTo(0f).And.LessThan(360f));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void PassesNonFiniteValuesThroughAsNaN(float value)
        {
            Assert.That(Angles.WrapDegrees(value), Is.NaN);
            Assert.That(Angles.WrapRadians(value), Is.NaN);
            Assert.That(Angles.PositiveDegrees(value), Is.NaN);
        }
    }
}

using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BodyCapsuleTests
    {
        private const float _tolerance = 1e-5f;

        private static readonly BodyCapsule _body = new BodyCapsule(4, new Vector3(0f, 1f, 0f), new Vector3(0f, 3f, 0f), 0.5f);

        [Test]
        public void TheCapsuleKeepsItsOwnerAndShape()
        {
            Assert.That(_body.Id, Is.EqualTo(4));
            Assert.That(_body.Bottom, Is.EqualTo(new Vector3(0f, 1f, 0f)));
            Assert.That(_body.Top, Is.EqualTo(new Vector3(0f, 3f, 0f)));
            Assert.That(_body.Radius, Is.EqualTo(0.5f));
            Assert.That(_body.Center, Is.EqualTo(new Vector3(0f, 2f, 0f)));
        }

        [Test]
        public void TheDistanceIsMeasuredFromTheSideOfTheShaft()
        {
            Assert.That(_body.DistanceToSurface(new Vector3(2f, 2f, 0f)), Is.EqualTo(1.5f).Within(_tolerance));
        }

        [Test]
        public void TheDistanceIsMeasuredFromTheRoundEnds()
        {
            Assert.That(_body.DistanceToSurface(new Vector3(0f, 5f, 0f)), Is.EqualTo(1.5f).Within(_tolerance));
            Assert.That(_body.DistanceToSurface(new Vector3(0f, -1f, 0f)), Is.EqualTo(1.5f).Within(_tolerance));
        }

        [Test]
        public void APointInsideIsANegativeDistance()
        {
            Assert.That(_body.DistanceToSurface(new Vector3(0.25f, 2f, 0f)), Is.EqualTo(-0.25f).Within(_tolerance));
        }

        [Test]
        public void ABadShapeIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new BodyCapsule(1, Vector3.Zero, Vector3.UnitY, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new BodyCapsule(1, Vector3.Zero, Vector3.UnitY, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new BodyCapsule(1, Vector3.Zero, Vector3.UnitY, float.NaN));
            Assert.Throws<ArgumentException>(() => _ = new BodyCapsule(1, new Vector3(float.NaN, 0f, 0f), Vector3.UnitY, 0.5f));
            Assert.Throws<ArgumentException>(() => _ = new BodyCapsule(1, Vector3.Zero, new Vector3(0f, float.PositiveInfinity, 0f), 0.5f));
        }
    }
}

using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WallKickTests
    {
        private const float _tolerance = 1e-5f;

        private static readonly Vector3 _awayFromRightWall = new Vector3(-1f, 0f, 0f);

        [Test]
        public void AKickKeepsTheSpeedAlongTheWallAndDropsTheRest()
        {
            var kicked = WallKick.Velocity(new Vector3(2f, -3f, 8f), _awayFromRightWall, 6f, 7f);

            Assert.That(kicked.X, Is.EqualTo(-7f).Within(_tolerance));
            Assert.That(kicked.Y, Is.EqualTo(6f));
            Assert.That(kicked.Z, Is.EqualTo(8f).Within(_tolerance));
        }

        [Test]
        public void AKickFromRestGoesStraightAwayFromTheWall()
        {
            var kicked = WallKick.Velocity(Vector3.Zero, new Vector3(0f, 0f, -1f), 5f, 9f);

            Assert.That(kicked, Is.EqualTo(new Vector3(0f, 5f, -9f)));
        }

        [Test]
        public void AFlatKickAlongTheWallAxisKeepsNoSidewaysSpeed()
        {
            var kicked = WallKick.Velocity(new Vector3(4f, -2f, 0f), _awayFromRightWall, 8f, 9f);

            Assert.That(kicked, Is.EqualTo(new Vector3(-9f, 8f, 0f)));
        }

        [Test]
        public void AlongTheWallDropsTheVerticalAndTheWallwardSpeed()
        {
            var along = WallKick.AlongWall(new Vector3(3f, 5f, -4f), _awayFromRightWall);

            Assert.That(along.X, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(along.Y, Is.Zero);
            Assert.That(along.Z, Is.EqualTo(-4f).Within(_tolerance));
        }

        [Test]
        public void TheKickRefusesNonFiniteValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Velocity(new Vector3(float.NaN, 0f, 0f), _awayFromRightWall, 6f, 7f));
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Velocity(Vector3.Zero, new Vector3(float.PositiveInfinity, 0f, 0f), 6f, 7f));
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Velocity(Vector3.Zero, _awayFromRightWall, float.NaN, 7f));
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Velocity(Vector3.Zero, _awayFromRightWall, 6f, float.NegativeInfinity));
        }

        [Test]
        public void FlyingTheKickedTickFollowsTheAverageOfTheStartAndEndSpeeds()
        {
            var end = WallKick.Fly(new Vector3(-6f, 6f, 2f), 20f, 0.1f, out var displacement);

            Assert.That(end.X, Is.EqualTo(-6f));
            Assert.That(end.Y, Is.EqualTo(4f).Within(_tolerance));
            Assert.That(end.Z, Is.EqualTo(2f));
            Assert.That(displacement.X, Is.EqualTo(-0.6f).Within(_tolerance));
            Assert.That(displacement.Y, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(displacement.Z, Is.EqualTo(0.2f).Within(_tolerance));
        }

        [Test]
        public void FlyingRefusesBadGravityOrTicks()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Fly(Vector3.Zero, -1f, 0.1f, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Fly(Vector3.Zero, float.PositiveInfinity, 0.1f, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Fly(Vector3.Zero, 20f, 0f, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WallKick.Fly(Vector3.Zero, 20f, float.NaN, out _));
        }
    }
}

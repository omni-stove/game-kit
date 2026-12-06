using System;
using System.Numerics;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class RailPathTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly float[] _twoFives = { 5f, 5f };
        private static readonly float[] _five = { 5f };
        private static readonly float[] _one = { 1f };

        [Test]
        public void EvenlySpacedPointsOnALineMakeAStraightPathAsLongAsTheLine()
        {
            var path = Straight(20f, 5f, 5f);

            Assert.That(path.Length, Is.EqualTo(20f).Within(_tolerance));
            Assert.That(path.SegmentCount, Is.EqualTo(2));
            Assert.That(path.SegmentLength(0), Is.EqualTo(10f).Within(_tolerance));
            Assert.That(path.SegmentLength(1), Is.EqualTo(10f).Within(_tolerance));
            AssertNear(path.PositionAt(5f), new Vector3(0f, 0f, 5f));
            AssertNear(path.PositionAt(15f), new Vector3(0f, 0f, 15f));
        }

        [Test]
        public void TheDurationIsEachSegmentLengthOverItsSpeed()
        {
            Assert.That(Straight(20f, 5f, 5f).Duration, Is.EqualTo(4f).Within(_tolerance));
            Assert.That(Straight(20f, 5f, 10f).Duration, Is.EqualTo(3f).Within(_tolerance));
        }

        [Test]
        public void ThePathPassesThroughEveryControlPoint()
        {
            var path = PathCatalog.Default.Find(PathCatalog.OpeningId);

            for (var i = 0; i < path.SegmentCount; i++)
            {
                AssertNear(path.PositionAt(path.SegmentStart(i)), path.Points[i]);
            }

            // 終わりの点は 3 次式を t = 1 で足し合わせて出すので、座標の大きさ (数百) に応じた丸めの誤差が乗る。
            AssertNear(path.PositionAt(path.Length), path.Points[path.Points.Count - 1], 1e-2f);
        }

        [Test]
        public void DistancesOutsideThePathStopAtItsEnds()
        {
            var path = Straight(20f, 5f, 5f);

            AssertNear(path.PositionAt(-3f), Vector3.Zero);
            AssertNear(path.PositionAt(50f), new Vector3(0f, 0f, 20f));
        }

        [Test]
        public void ALevelPathFacesAheadWithUpAboveAndRightToTheRight()
        {
            var pose = Straight(20f, 5f, 5f).PoseAt(7f);

            AssertNear(pose.Forward, Vector3.UnitZ);
            AssertNear(pose.Up, Vector3.UnitY);
            AssertNear(pose.Right, Vector3.UnitX);
        }

        [Test]
        public void ATurningPathKeepsItsDirectionsAtRightAnglesAndOfLengthOne()
        {
            var path = PathCatalog.Default.Find(PathCatalog.OpeningId);

            for (var d = 0f; d <= path.Length; d += path.Length / 50f)
            {
                var pose = path.PoseAt(d);
                Assert.That(pose.Forward.Length(), Is.EqualTo(1f).Within(_tolerance), "forward at " + d);
                Assert.That(pose.Up.Length(), Is.EqualTo(1f).Within(_tolerance), "up at " + d);
                Assert.That(pose.Right.Length(), Is.EqualTo(1f).Within(_tolerance), "right at " + d);
                Assert.That(Vector3.Dot(pose.Forward, pose.Up), Is.EqualTo(0f).Within(_tolerance), "forward・up at " + d);
                Assert.That(Vector3.Dot(pose.Forward, pose.Right), Is.EqualTo(0f).Within(_tolerance), "forward・right at " + d);
                Assert.That(Vector3.Dot(pose.Up, pose.Right), Is.EqualTo(0f).Within(_tolerance), "up・right at " + d);
                Assert.That(pose.Up.Y, Is.GreaterThan(0f), "up stays above the horizon at " + d);
            }
        }

        [Test]
        public void ThePathFacesAlongItsTurn()
        {
            var path = new RailPath("bend", new[] { Vector3.Zero, new Vector3(0f, 0f, 10f), new Vector3(10f, 0f, 20f) }, _twoFives);

            var pose = path.PoseAt(path.SegmentStart(1));

            Assert.That(pose.Forward.X, Is.GreaterThan(0f), "the path at the second point already turns right");
            Assert.That(pose.Forward.Z, Is.GreaterThan(0f));
        }

        [Test]
        public void AStraightUpPathStillHasADirectionToTheRight()
        {
            var path = new RailPath("lift", new[] { Vector3.Zero, new Vector3(0f, 10f, 0f) }, _five);

            var pose = path.PoseAt(5f);

            AssertNear(pose.Forward, Vector3.UnitY);
            AssertNear(pose.Right, Vector3.UnitX);
            AssertNear(pose.Up, -Vector3.UnitZ);
        }

        [Test]
        public void TheSpeedIsTheSpeedOfTheSegmentHoldingTheDistance()
        {
            var path = Straight(20f, 5f, 10f);

            Assert.That(path.SegmentAt(0f), Is.EqualTo(0));
            Assert.That(path.SpeedAt(9f), Is.EqualTo(5f));
            Assert.That(path.SegmentAt(path.SegmentStart(1)), Is.EqualTo(1), "a boundary belongs to the segment after it");
            Assert.That(path.SpeedAt(path.SegmentStart(1)), Is.EqualTo(10f));
            Assert.That(path.SegmentAt(path.Length), Is.EqualTo(1), "the end belongs to the last segment");
        }

        [Test]
        public void APoseTurnsSideAndUpOffsetsIntoPositionsAndBack()
        {
            var pose = Straight(20f, 5f, 5f).PoseAt(10f);

            var world = pose.ToWorld(new Vector2(2f, 3f), 4f);

            AssertNear(world, new Vector3(2f, 3f, 14f));
            Assert.That(Vector2.Distance(pose.ToOffset(world), new Vector2(2f, 3f)), Is.LessThan(_tolerance));
        }

        [Test]
        public void TheIdIsTrimmed()
        {
            Assert.That(new RailPath("  bend ", new[] { Vector3.Zero, Vector3.UnitZ }, _one).Id, Is.EqualTo("bend"));
        }

        [Test]
        public void APathNeedsAnIdTwoPointsAndOneSpeedPerSegment()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => new RailPath(" ", _two, _oneSpeed)).ParamName, Is.EqualTo("id"));
            Assert.That(Assert.Throws<ArgumentException>(() => new RailPath("p", _onePoint, Array.Empty<float>())).ParamName, Is.EqualTo("points"));
            Assert.That(Assert.Throws<ArgumentException>(() => new RailPath("p", _two, _twoSpeeds)).ParamName, Is.EqualTo("speeds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new RailPath("p", _two, _zeroSpeed)).ParamName, Is.EqualTo("speeds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new RailPath("p", _two, _infiniteSpeed)).ParamName, Is.EqualTo("speeds"));
        }

        private static readonly Vector3[] _two = { Vector3.Zero, Vector3.UnitZ };
        private static readonly Vector3[] _onePoint = { Vector3.Zero };
        private static readonly Vector3[] _repeated = { Vector3.Zero, Vector3.UnitZ, Vector3.UnitZ };
        private static readonly Vector3[] _notANumber = { Vector3.Zero, new Vector3(float.NaN, 0f, 1f) };
        private static readonly float[] _oneSpeed = { 1f };
        private static readonly float[] _twoSpeeds = { 1f, 2f };
        private static readonly float[] _zeroSpeed = { 0f };
        private static readonly float[] _infiniteSpeed = { float.PositiveInfinity };
        private static readonly float[] _equalSpeeds = { 1f, 1f };

        [Test]
        public void TwoSamePointsInARowAreRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => new RailPath("p", _repeated, _equalSpeeds));

            Assert.That(e.ParamName, Is.EqualTo("points"));
            Assert.That(e.Message, Does.Contain("points[2]"));
        }

        [Test]
        public void APointThatIsNotANumberIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => new RailPath("p", _notANumber, _oneSpeed));

            Assert.That(e.ParamName, Is.EqualTo("points"));
        }

        public static RailPath Straight(float length, float firstSpeed, float secondSpeed)
        {
            return new RailPath(
                "straight",
                new[] { Vector3.Zero, new Vector3(0f, 0f, length / 2f), new Vector3(0f, 0f, length) },
                new[] { firstSpeed, secondSpeed });
        }

        public static void AssertNear(Vector3 actual, Vector3 expected, float tolerance = _tolerance)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(tolerance), "expected " + expected + " but was " + actual);
        }
    }
}

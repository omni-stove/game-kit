using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LadderSpanTests
    {
        private const float _radius = 0.5f;
        private const float _grab = 0.4f;
        private const float _minSpeed = 0.5f;
        private const float _minDot = 0.5f;
        private const float _topDepth = 0.3f;

        // 原点に下端があり、+Z を向いてつかまる高さ 3m・幅 0.8m のはしご。上の足場は +Z 側に広がる。
        private static readonly LadderSpan _span = new LadderSpan(Vector3.Zero, new Vector3(0f, 0f, 2f), 3f, 0.8f);

        private static readonly Vector3 _towardLadder = new Vector3(0f, 0f, 3f);
        private static readonly Vector3 _awayFromLadder = new Vector3(0f, 0f, -3f);

        [Test]
        public void FacingIsTheNormalizedHorizontalPart()
        {
            var span = new LadderSpan(new Vector3(1f, 2f, 3f), new Vector3(3f, 5f, 0f), 2f, 1f);

            Assert.That(span.Facing.X, Is.EqualTo(1f).Within(1e-6f));
            Assert.That(span.Facing.Y, Is.EqualTo(0f));
            Assert.That(span.Facing.Z, Is.EqualTo(0f).Within(1e-6f));
            Assert.That(span.Top, Is.EqualTo(new Vector3(1f, 4f, 3f)));
        }

        [Test]
        public void RightIsToTheClimbersRight()
        {
            var right = _span.Right;

            Assert.That(right.X, Is.EqualTo(1f).Within(1e-6f), "facing +Z, the right is +X");
            Assert.That(right.Z, Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void TheClimberHangsInFrontOfTheFaceAndStepsOntoThePlatformAtTheTop()
        {
            var feet = _span.FeetAt(1.5f, _radius);
            Assert.That(feet.Y, Is.EqualTo(1.5f));
            Assert.That(feet.Z, Is.EqualTo(-(_radius + LadderSpan.FaceGap)).Within(1e-6f));

            var exit = _span.TopExit(_radius);
            Assert.That(exit.Y, Is.EqualTo(3f));
            Assert.That(exit.Z, Is.EqualTo(_radius + LadderSpan.FaceGap).Within(1e-6f), "the whole body is on the platform");
        }

        [Test]
        public void TheClimbPathGoesUpTheLadderOrDownIt()
        {
            var up = _span.ClimbPath(true, _radius);
            var down = _span.ClimbPath(false, _radius);

            Assert.That(up, Is.EqualTo(new[] { _span.FeetAt(0f, _radius), _span.FeetAt(3f, _radius), _span.TopExit(_radius) }));
            Assert.That(down, Is.EqualTo(new[] { _span.TopExit(_radius), _span.FeetAt(3f, _radius), _span.FeetAt(0f, _radius) }));
        }

        [Test]
        public void TheLinkRunsFromTheGroundInFrontToThePlatform()
        {
            var bottom = _span.LinkBottom(0.8f);
            var top = _span.LinkTop(0.8f);

            Assert.That(bottom.Z, Is.EqualTo(-0.8f).Within(1e-6f));
            Assert.That(bottom.Y, Is.EqualTo(0f));
            Assert.That(top.Z, Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(top.Y, Is.EqualTo(3f));
        }

        [Test]
        public void WalkingIntoTheLadderFromTheFrontGrabsIt()
        {
            var feet = new Vector3(0.2f, 0f, -0.7f);

            Assert.That(_span.Probe(feet, _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.Front));
            Assert.That(_span.Probe(feet + new Vector3(0f, 1.5f, 0f), _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.Front), "in the air halfway up");
        }

        [Test]
        public void StandingStillWalkingAwayOrPassingByDoesNotGrab()
        {
            var feet = new Vector3(0f, 0f, -0.7f);

            Assert.That(_span.Probe(feet, Vector3.Zero, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "not moving");
            Assert.That(_span.Probe(feet, _awayFromLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "walking away");
            Assert.That(_span.Probe(feet, new Vector3(3f, 0f, 0f), _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "walking along the wall");
            Assert.That(_span.Probe(feet, new Vector3(0f, 0f, 0.2f), _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "too slow");
        }

        [Test]
        public void TooFarAwayToTheSideOrAboveDoesNotGrab()
        {
            Assert.That(_span.Probe(new Vector3(0f, 0f, -1f), _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "out of reach");
            Assert.That(_span.Probe(new Vector3(0.5f, 0f, -0.7f), _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "beside the ladder");
            Assert.That(_span.Probe(new Vector3(0f, -0.5f, -0.7f), _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "below the bottom");
            Assert.That(_span.Probe(new Vector3(0f, 2.9f, -0.7f), _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "next to the top");
        }

        [Test]
        public void WalkingOffTheEdgeOfThePlatformGrabsTheTop()
        {
            var feet = new Vector3(0f, 3f, 0.6f);

            Assert.That(_span.Probe(feet, _awayFromLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.Top));
            Assert.That(_span.Probe(feet, _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "walking deeper into the platform");
            Assert.That(_span.Probe(new Vector3(0f, 3f, 1.5f), _awayFromLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "too far from the edge");
            Assert.That(_span.Probe(new Vector3(0f, 2f, 0.6f), _awayFromLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "not on the platform");
        }

        [Test]
        public void NonFiniteInputsDoNotGrab()
        {
            var feet = new Vector3(0f, 0f, -0.7f);

            Assert.That(_span.Probe(new Vector3(float.NaN, 0f, -0.7f), _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None));
            Assert.That(_span.Probe(feet, new Vector3(0f, 0f, float.PositiveInfinity), _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None));
            Assert.That(_span.Probe(feet, _towardLadder, float.NaN, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None));
            Assert.That(_span.Probe(feet, _towardLadder, _radius, -1f, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.None));
        }

        [Test]
        public void TheApproachAndTopEntryLimitsAreTheGivenOnes()
        {
            var feet = new Vector3(0f, 0f, -0.6f);
            var slow = new Vector3(0f, 0f, 0.8f);
            var slanted = new Vector3(MathF.Sin(1f), 0f, MathF.Cos(1f)) * 3f;
            var nearTop = new Vector3(0f, 2.5f, -0.6f);

            Assert.That(_span.Probe(feet, slow, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.Front));
            Assert.That(_span.Probe(feet, slow, _radius, _grab, 1f, _minDot, _topDepth), Is.EqualTo(LadderEntry.None), "0.8 m/s is slower than 1 m/s");
            Assert.That(_span.Probe(feet, slanted, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.Front), "cos 57° ≈ 0.54");
            Assert.That(_span.Probe(feet, slanted, _radius, _grab, _minSpeed, 0.8f, _topDepth), Is.EqualTo(LadderEntry.None));
            Assert.That(_span.Probe(nearTop, _towardLadder, _radius, _grab, _minSpeed, _minDot, _topDepth), Is.EqualTo(LadderEntry.Front));
            Assert.That(_span.Probe(nearTop, _towardLadder, _radius, _grab, _minSpeed, _minDot, 1f), Is.EqualTo(LadderEntry.None), "2.5 m is above 3 - 1 m");
        }

        [Test]
        public void TheApproachAndTopEntryLimitsAreChecked()
        {
            var feet = new Vector3(0f, 0f, -0.7f);

            Assert.Throws<ArgumentOutOfRangeException>(() => _span.Probe(feet, _towardLadder, _radius, _grab, -1f, _minDot, _topDepth));
            Assert.Throws<ArgumentOutOfRangeException>(() => _span.Probe(feet, _towardLadder, _radius, _grab, float.NaN, _minDot, _topDepth));
            Assert.Throws<ArgumentOutOfRangeException>(() => _span.Probe(feet, _towardLadder, _radius, _grab, _minSpeed, 1.5f, _topDepth));
            Assert.Throws<ArgumentOutOfRangeException>(() => _span.Probe(feet, _towardLadder, _radius, _grab, _minSpeed, float.NaN, _topDepth));
            Assert.Throws<ArgumentOutOfRangeException>(() => _span.Probe(feet, _towardLadder, _radius, _grab, _minSpeed, _minDot, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _span.Probe(feet, _towardLadder, _radius, _grab, _minSpeed, _minDot, float.PositiveInfinity));
        }

        [Test]
        public void TheShapeIsChecked()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LadderSpan(new Vector3(float.NaN, 0f, 0f), Vector3.UnitZ, 3f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LadderSpan(Vector3.Zero, Vector3.UnitY, 3f, 1f), "straight up has no horizontal part");
            Assert.Throws<ArgumentOutOfRangeException>(() => new LadderSpan(Vector3.Zero, Vector3.Zero, 3f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LadderSpan(Vector3.Zero, Vector3.UnitZ, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LadderSpan(Vector3.Zero, Vector3.UnitZ, float.PositiveInfinity, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LadderSpan(Vector3.Zero, Vector3.UnitZ, 3f, -1f));
        }
    }
}

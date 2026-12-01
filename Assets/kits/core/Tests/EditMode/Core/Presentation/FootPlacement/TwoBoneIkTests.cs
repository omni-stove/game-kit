using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TwoBoneIkTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly Vector3 _hip = new Vector3(0f, 2f, 0f);
        private static readonly Vector3 _knee = new Vector3(0f, 1f, 0f);
        private static readonly Vector3 _ankle = Vector3.Zero;
        private static readonly Vector3 _forwardPole = new Vector3(0f, 1f, 1f);

        [Test]
        public void AStraightLegBendsTheKneeTowardThePole()
        {
            var result = TwoBoneIk.Solve(_hip, _knee, _ankle, _forwardPole, new Vector3(0f, 0.5f, 0f));

            // 付け根から目標まで 1.5、骨は 1 と 1。膝は下へ 0.75、前へ sqrt(1 - 0.75^2) に出る。
            AssertNear(new Vector3(0f, 1.25f, 0.661438f), result.MidPosition);
            AssertNear(new Vector3(0f, 0.5f, 0f), result.TipPosition);
            Assert.That(result.Reached, Is.True);
            AssertRotationsMoveTheBones(_hip, _knee, _ankle, result);
        }

        [Test]
        public void ABentLegReachesAReachableTarget()
        {
            var knee = new Vector3(0f, 1.2f, 0.6f);
            var ankle = new Vector3(0f, 0.4f, 0f);
            var target = new Vector3(0.3f, 0.7f, 0.2f);

            var result = TwoBoneIk.Solve(_hip, knee, ankle, new Vector3(0f, 1.2f, 2f), target);

            AssertNear(target, result.TipPosition);
            Assert.That(Vector3.Distance(_hip, result.MidPosition), Is.EqualTo(1f).Within(_tolerance));
            Assert.That(Vector3.Distance(result.MidPosition, result.TipPosition), Is.EqualTo(1f).Within(_tolerance));
            Assert.That(result.MidPosition.Z, Is.GreaterThan(0.2f), "the knee stays on the pole side");
            Assert.That(result.Reached, Is.True);
            AssertRotationsMoveTheBones(_hip, knee, ankle, result);
        }

        [Test]
        public void TheKneeTurnsToAPoleOnTheOtherSide()
        {
            var knee = new Vector3(0f, 1.2f, 0.6f);
            var ankle = new Vector3(0f, 0.4f, 0f);

            var result = TwoBoneIk.Solve(_hip, knee, ankle, new Vector3(2f, 1.2f, 0f), ankle);

            // 付け根から目標まで 1.6 なので膝は下へ 0.8、横へ 0.6 に出る。
            AssertNear(new Vector3(0.6f, 1.2f, 0f), result.MidPosition);
            AssertNear(ankle, result.TipPosition);
        }

        [Test]
        public void AnUnreachableTargetStretchesTheLegAndKeepsTheBoneLengths()
        {
            var result = TwoBoneIk.Solve(_hip, _knee, _ankle, _forwardPole, new Vector3(3f, 2f, 0f));

            AssertNear(new Vector3(1f, 2f, 0f), result.MidPosition);
            AssertNear(new Vector3(2f, 2f, 0f), result.TipPosition);
            Assert.That(result.Reached, Is.False);
            AssertRotationsMoveTheBones(_hip, _knee, _ankle, result);
        }

        [Test]
        public void ATargetStraightBelowAndOutOfReachLeavesTheStraightLegAsItIs()
        {
            var result = TwoBoneIk.Solve(_hip, _knee, _ankle, _forwardPole, new Vector3(0f, -3f, 0f));

            AssertNear(_knee, result.MidPosition);
            AssertNear(_ankle, result.TipPosition);
            Assert.That(result.Reached, Is.False);
        }

        [Test]
        public void ATargetTooCloseFoldsTheLegAsFarAsTheBonesAllow()
        {
            var hip = new Vector3(0f, 2f, 0f);
            var knee = new Vector3(0f, 1f, 0f);
            var ankle = new Vector3(0f, 0.5f, 0f);

            var result = TwoBoneIk.Solve(hip, knee, ankle, _forwardPole, new Vector3(0f, 1.9f, 0f));

            Assert.That(Vector3.Distance(hip, result.TipPosition), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(Vector3.Distance(hip, result.MidPosition), Is.EqualTo(1f).Within(_tolerance));
            Assert.That(Vector3.Distance(result.MidPosition, result.TipPosition), Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(result.Reached, Is.False);
        }

        [Test]
        public void ATargetAtTheTipDoesNotMoveTheLeg()
        {
            var knee = new Vector3(0f, 1.2f, 0.6f);
            var ankle = new Vector3(0f, 0.4f, 0f);

            var result = TwoBoneIk.Solve(_hip, knee, ankle, new Vector3(0f, 1.2f, 2f), ankle);

            AssertNear(knee, result.MidPosition);
            AssertNear(ankle, result.TipPosition);
            AssertIdentity(result.RootRotation);
            AssertIdentity(result.MidRotation);
        }

        [Test]
        public void FromToTurnsOppositeDirectionsHalfwayRound()
        {
            var rotation = TwoBoneIk.FromTo(Vector3.UnitY, -Vector3.UnitY);

            AssertNear(-Vector3.UnitY, Vector3.Transform(Vector3.UnitY, rotation));
            AssertIdentity(TwoBoneIk.FromTo(Vector3.Zero, Vector3.UnitX));
        }

        [Test]
        public void InvalidBonesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => TwoBoneIk.Solve(_hip, _hip, _ankle, _forwardPole, _ankle));
            Assert.Throws<ArgumentException>(() => TwoBoneIk.Solve(_hip, _knee, _knee, _forwardPole, _ankle));
            Assert.Throws<ArgumentOutOfRangeException>(() => TwoBoneIk.Solve(_hip, _knee, _ankle, _forwardPole, new Vector3(float.NaN, 0f, 0f)));
        }

        // Unity で付け根の世界の向きに RootRotation、そのあと中間に MidRotation を掛けたときと同じ順で骨を回す。
        private static void AssertRotationsMoveTheBones(Vector3 root, Vector3 mid, Vector3 tip, TwoBoneIkResult result)
        {
            var movedMid = root + Vector3.Transform(mid - root, result.RootRotation);
            var movedTip = movedMid + Vector3.Transform(Vector3.Transform(tip - mid, result.RootRotation), result.MidRotation);

            AssertNear(result.MidPosition, movedMid);
            AssertNear(result.TipPosition, movedTip);
        }

        private static void AssertNear(Vector3 expected, Vector3 actual)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance), "x");
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance), "y");
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance), "z");
        }

        private static void AssertIdentity(Quaternion rotation)
        {
            Assert.That(Math.Abs(rotation.W), Is.EqualTo(1f).Within(_tolerance));
        }
    }
}

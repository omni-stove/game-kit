using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChainIkTests
    {
        private const float _tolerance = 1e-4f;

        // 反復で求めた中間の関節は、先端が許容誤差 (1mm) の内に入った時点の形なので、それより粗く比べる。
        private const float _jointTolerance = 1e-2f;

        private static readonly Vector3[] _straightLeg =
        {
            new Vector3(0f, 2f, 0f),
            new Vector3(0f, 1f, 0f),
            Vector3.Zero,
        };

        private static readonly Vector3[] _straightArm =
        {
            new Vector3(0f, 3f, 0f),
            new Vector3(0f, 2f, 0f),
            new Vector3(0f, 1f, 0f),
            Vector3.Zero,
        };

        private static readonly Vector3[] _bentTail =
        {
            new Vector3(0f, 3f, 0f),
            new Vector3(0f, 2f, 0.3f),
            new Vector3(0.2f, 1f, 0.1f),
            Vector3.Zero,
        };

        [Test]
        public void TheTipReachesAReachableTargetWithinTheTolerance()
        {
            var spec = new ChainIkSpec(iterations: 32);
            var target = new Vector3(1f, 1f, 0.5f);

            var result = ChainIk.Solve(_straightArm, target, spec: spec);

            Assert.That(Vector3.Distance(Tip(result), target), Is.LessThanOrEqualTo(spec.Tolerance));
            Assert.That(result.Reached, Is.True);
            AssertNear(_straightArm[0], result.Positions[0]);
            AssertRotationsMoveTheBones(_straightArm, result);
        }

        [Test]
        public void ABentChainReachesATargetWithTheDefaultSpec()
        {
            var target = new Vector3(0.8f, 1.2f, 0.6f);

            var result = ChainIk.Solve(_bentTail, target);

            Assert.That(Vector3.Distance(Tip(result), target), Is.LessThanOrEqualTo(ChainIkSpec.DefaultTolerance));
            Assert.That(result.Reached, Is.True);
            AssertRotationsMoveTheBones(_bentTail, result);
        }

        [Test]
        public void AnUnreachableTargetStretchesTheChainTowardIt()
        {
            var joints = new[]
            {
                new Vector3(0f, 2f, 0f),
                new Vector3(0f, 1f, 0f),
                Vector3.Zero,
                new Vector3(0f, -0.5f, 0f),
            };

            var result = ChainIk.Solve(joints, new Vector3(5f, 2f, 0f));

            AssertNear(new Vector3(0f, 2f, 0f), result.Positions[0]);
            AssertNear(new Vector3(1f, 2f, 0f), result.Positions[1]);
            AssertNear(new Vector3(2f, 2f, 0f), result.Positions[2]);
            AssertNear(new Vector3(2.5f, 2f, 0f), result.Positions[3]);
            Assert.That(result.Reached, Is.False);
            AssertRotationsMoveTheBones(joints, result);
        }

        [Test]
        public void AnObliqueUnreachableTargetIsFacedByTheFullyStretchedChain()
        {
            var target = new Vector3(3f, 5f, 4f);

            var result = ChainIk.Solve(_bentTail, target, new Vector3(0f, 2f, 2f));

            var root = _bentTail[0];
            var reach = Tip(result) - root;
            Assert.That(reach.Length(), Is.EqualTo(TotalLength(_bentTail)).Within(_tolerance));
            Assert.That(Vector3.Dot(Vector3.Normalize(reach), Vector3.Normalize(target - root)), Is.EqualTo(1f).Within(_tolerance));
            for (var i = 1; i < result.Positions.Count - 1; i++)
            {
                var along = Vector3.Normalize(result.Positions[i] - root);
                Assert.That(Vector3.Dot(along, Vector3.Normalize(target - root)), Is.EqualTo(1f).Within(_tolerance), "joint " + i + " lies on the line");
            }

            Assert.That(result.Reached, Is.False);
        }

        [Test]
        public void TheBoneLengthsAreKept()
        {
            var result = ChainIk.Solve(_bentTail, new Vector3(0.8f, 1.2f, 0.6f), new Vector3(0f, 2f, 2f));

            Assert.That(result.Positions.Count, Is.EqualTo(_bentTail.Length));
            Assert.That(result.Rotations.Count, Is.EqualTo(_bentTail.Length - 1));
            for (var i = 0; i < _bentTail.Length - 1; i++)
            {
                var expected = Vector3.Distance(_bentTail[i], _bentTail[i + 1]);
                Assert.That(Vector3.Distance(result.Positions[i], result.Positions[i + 1]), Is.EqualTo(expected).Within(_tolerance), "bone " + i);
            }
        }

        [Test]
        public void AStraightLegBendsTowardThePole()
        {
            var target = new Vector3(0f, 0.5f, 0f);

            var result = ChainIk.Solve(_straightLeg, target, new Vector3(0f, 1f, 1f));

            // 付け根から目標まで 1.5、骨は 1 と 1。膝は下へ 0.75、前へ sqrt(1 - 0.75^2) に出る (TwoBoneIk と同じ形)。
            AssertNear(new Vector3(0f, 1.25f, 0.661438f), result.Positions[1], _jointTolerance);
            Assert.That(Vector3.Distance(Tip(result), target), Is.LessThanOrEqualTo(ChainIkSpec.DefaultTolerance));
            Assert.That(result.Reached, Is.True);
            AssertRotationsMoveTheBones(_straightLeg, result);
        }

        [Test]
        public void AStraightLegBendsTowardAPoleBehind()
        {
            var result = ChainIk.Solve(_straightLeg, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 1f, -1f));

            AssertNear(new Vector3(0f, 1.25f, -0.661438f), result.Positions[1], _jointTolerance);
        }

        [Test]
        public void ABentLegTurnsToAPoleOnTheOtherSide()
        {
            var joints = new[]
            {
                new Vector3(0f, 2f, 0f),
                new Vector3(0f, 1.2f, 0.6f),
                new Vector3(0f, 0.4f, 0f),
            };

            var result = ChainIk.Solve(joints, new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 0f));

            AssertNear(new Vector3(0.661438f, 1.25f, 0f), result.Positions[1], _jointTolerance);
            AssertRotationsMoveTheBones(joints, result);
        }

        [Test]
        public void EveryJointOfALongerChainBendsToThePoleSide()
        {
            var result = ChainIk.Solve(_straightArm, new Vector3(0f, 1.5f, 0f), new Vector3(0f, 1.5f, 2f), new ChainIkSpec(iterations: 32));

            Assert.That(result.Reached, Is.True);
            Assert.That(result.Positions[1].Z, Is.GreaterThan(0f));
            Assert.That(result.Positions[2].Z, Is.GreaterThan(0f));
            Assert.That(result.Positions[1].X, Is.EqualTo(0f).Within(_jointTolerance));
            Assert.That(result.Positions[2].X, Is.EqualTo(0f).Within(_jointTolerance));
        }

        [Test]
        public void ATargetAtTheTipDoesNotMoveTheChain()
        {
            var result = ChainIk.Solve(_bentTail, _bentTail[3], new Vector3(5f, 0f, 0f));

            for (var i = 0; i < _bentTail.Length; i++)
            {
                AssertNear(_bentTail[i], result.Positions[i]);
            }

            for (var i = 0; i < result.Rotations.Count; i++)
            {
                AssertIdentity(result.Rotations[i]);
            }

            Assert.That(result.Reached, Is.True);
        }

        [Test]
        public void InvalidInputsAreRejected()
        {
            var nan = new Vector3(float.NaN, 0f, 0f);
            var infinity = new Vector3(0f, float.PositiveInfinity, 0f);

            Assert.Throws<ArgumentNullException>(() => ChainIk.Solve(null, Vector3.Zero));
            Assert.Throws<ArgumentException>(() => ChainIk.Solve(new Vector3[0], Vector3.Zero));
            Assert.Throws<ArgumentException>(() => ChainIk.Solve(new[] { _straightLeg[0], _straightLeg[1] }, Vector3.Zero));
            Assert.Throws<ArgumentException>(() => ChainIk.Solve(new[] { _straightLeg[0], _straightLeg[0], _straightLeg[2] }, Vector3.Zero));
            Assert.Throws<ArgumentException>(() => ChainIk.Solve(new[] { _straightLeg[0], _straightLeg[1], _straightLeg[1] }, Vector3.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => ChainIk.Solve(new[] { _straightLeg[0], nan, _straightLeg[2] }, Vector3.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => ChainIk.Solve(new[] { _straightLeg[0], _straightLeg[1], infinity }, Vector3.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => ChainIk.Solve(_straightLeg, nan));
            Assert.Throws<ArgumentOutOfRangeException>(() => ChainIk.Solve(_straightLeg, Vector3.Zero, infinity));
        }

        // Unity で付け根から順に、骨の世界の向きへ Rotations[i] を左から掛けたときと同じく、その骨から先をすべて回す。
        private static void AssertRotationsMoveTheBones(IReadOnlyList<Vector3> joints, ChainIkResult result)
        {
            var moved = new Vector3[joints.Count];
            for (var i = 0; i < moved.Length; i++)
            {
                moved[i] = joints[i];
            }

            for (var bone = 0; bone < result.Rotations.Count; bone++)
            {
                for (var child = bone + 1; child < moved.Length; child++)
                {
                    moved[child] = moved[bone] + Vector3.Transform(moved[child] - moved[bone], result.Rotations[bone]);
                }
            }

            for (var i = 0; i < moved.Length; i++)
            {
                AssertNear(result.Positions[i], moved[i], 1e-3f);
            }
        }

        private static Vector3 Tip(ChainIkResult result)
        {
            return result.Positions[result.Positions.Count - 1];
        }

        private static float TotalLength(IReadOnlyList<Vector3> joints)
        {
            var total = 0f;
            for (var i = 0; i < joints.Count - 1; i++)
            {
                total += Vector3.Distance(joints[i], joints[i + 1]);
            }

            return total;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = _tolerance)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(tolerance), "x");
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(tolerance), "y");
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(tolerance), "z");
        }

        private static void AssertIdentity(Quaternion rotation)
        {
            Assert.That(Math.Abs(rotation.W), Is.EqualTo(1f).Within(_tolerance));
        }
    }
}

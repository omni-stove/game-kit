using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FootGroundSolverTests
    {
        private const float _tolerance = 1e-5f;

        // 既定の足の裏の厚み 0.08 のぶん、平地で立つ足首は床から 0.08 の高さにある。
        private static readonly Vector3 _leftFoot = new Vector3(-0.1f, 0.08f, 0f);
        private static readonly Vector3 _rightFoot = new Vector3(0.1f, 0.08f, 0.2f);

        private static readonly FootGroundSolver _solver = new FootGroundSolver(FootPlacementSpec.Default);

        [Test]
        public void FeetOnFlatGroundStayWhereTheAnimationPutsThem()
        {
            var swingFoot = new Vector3(0.1f, 0.25f, 0.3f);

            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), swingFoot, Flat(swingFoot, 0f), 1f);

            AssertNear(_leftFoot, pose.Left.Position);
            AssertNear(swingFoot, pose.Right.Position);
            AssertIdentity(pose.Left.Tilt);
            AssertIdentity(pose.Right.Tilt);
            Assert.That(pose.Left.Grounded, Is.True);
            Assert.That(pose.Right.Grounded, Is.True);
            Assert.That(pose.PelvisDrop, Is.Zero);
        }

        [Test]
        public void ThePelvisDropsSoTheLowerFootReachesTheStepBelow()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, Flat(_rightFoot, -0.2f), 1f);

            AssertNear(_leftFoot, pose.Left.Position);
            AssertNear(new Vector3(0.1f, -0.12f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.EqualTo(0.2f).Within(_tolerance));
        }

        [Test]
        public void ThePelvisDropStopsAtTheLimit()
        {
            var solver = new FootGroundSolver(new FootPlacementSpec(maxPelvisDrop: 0.3f));

            var pose = solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, Flat(_rightFoot, -0.45f), 1f);

            AssertNear(new Vector3(0.1f, -0.37f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.EqualTo(0.3f).Within(_tolerance));
        }

        [Test]
        public void AHigherStepLiftsTheFootButNotThePelvis()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, Flat(_rightFoot, 0.2f), 1f);

            AssertNear(new Vector3(0.1f, 0.28f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.Zero);
        }

        [Test]
        public void TheFloorHeightIsWhereTheAnimationStands()
        {
            var left = _leftFoot + new Vector3(0f, 3f, 0f);
            var right = _rightFoot + new Vector3(0f, 3f, 0f);

            var pose = _solver.Solve(3f, left, Flat(left, 3f), right, Flat(right, 2.8f), 1f);

            AssertNear(left, pose.Left.Position);
            AssertNear(new Vector3(0.1f, 2.88f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.EqualTo(0.2f).Within(_tolerance));
        }

        [Test]
        public void WeightZeroKeepsTheAnimation()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, Flat(_rightFoot, -0.2f), 0f);

            AssertNear(_leftFoot, pose.Left.Position);
            AssertNear(_rightFoot, pose.Right.Position);
            AssertIdentity(pose.Right.Tilt);
            Assert.That(pose.PelvisDrop, Is.Zero);
        }

        [Test]
        public void HalfWeightGoesHalfway()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, Flat(_rightFoot, -0.2f), 0.5f);

            AssertNear(_leftFoot, pose.Left.Position);
            AssertNear(new Vector3(0.1f, -0.02f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.EqualTo(0.1f).Within(_tolerance));
        }

        [Test]
        public void AFootWithoutGroundGoesDownWithThePelvis()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, -0.2f), _rightFoot, FootGroundHit.None, 1f);

            AssertNear(new Vector3(-0.1f, -0.12f, 0f), pose.Left.Position);
            AssertNear(new Vector3(0.1f, -0.12f, 0.2f), pose.Right.Position);
            Assert.That(pose.Right.Grounded, Is.False);
            AssertIdentity(pose.Right.Tilt);
            Assert.That(pose.PelvisDrop, Is.EqualTo(0.2f).Within(_tolerance));
        }

        [Test]
        public void GroundOutsideTheRayIsIgnored()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0.6f), _rightFoot, Flat(_rightFoot, -0.6f), 1f);

            AssertNear(_leftFoot, pose.Left.Position);
            AssertNear(_rightFoot, pose.Right.Position);
            Assert.That(pose.Left.Grounded, Is.False);
            Assert.That(pose.Right.Grounded, Is.False);
            Assert.That(pose.PelvisDrop, Is.Zero);
        }

        [Test]
        public void TheAnkleTiltsToTheSlopeAndRisesByTheSoleOnIt()
        {
            var normal = SlopeNormal(20f);

            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, new FootGroundHit(new Vector3(0.1f, 0f, 0.2f), normal), 1f);

            AssertNear(normal, Vector3.Transform(Vector3.UnitY, pose.Right.Tilt));

            // 0.08 + 0.08 * (1 / cos 20° - 1)
            AssertNear(new Vector3(0.1f, 0.0851342f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.Zero);
        }

        [Test]
        public void TheTiltStopsAtTheLimit()
        {
            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, new FootGroundHit(new Vector3(0.1f, 0f, 0.2f), SlopeNormal(45f)), 1f);

            AssertNear(SlopeNormal(30f), Vector3.Transform(Vector3.UnitY, pose.Right.Tilt));

            // 0.08 + 0.08 * (1 / cos 30° - 1)
            AssertNear(new Vector3(0.1f, 0.0923760f, 0.2f), pose.Right.Position);
        }

        [Test]
        public void TheSlopeIsExtendedFromTheHitToUnderTheFoot()
        {
            var hit = new FootGroundHit(new Vector3(0.1f, 0f, 0.1f), SlopeNormal(45f));

            var pose = _solver.Solve(0f, _leftFoot, Flat(_leftFoot, 0f), _rightFoot, hit, 1f);

            // 45° の斜面は 0.1 先で 0.1 下がる。0.08 - 0.1 + 0.08 * (1 / cos 30° - 1)
            AssertNear(new Vector3(0.1f, -0.0076240f, 0.2f), pose.Right.Position);
            Assert.That(pose.PelvisDrop, Is.EqualTo(0.087624f).Within(_tolerance));
        }

        [Test]
        public void TheRayStartsAboveTheFloorUnderTheFoot()
        {
            Assert.That(_solver.RayOrigin(new Vector3(0.1f, 0.3f, 0.2f), 1f), Is.EqualTo(new Vector3(0.1f, 1.5f, 0.2f)));
            Assert.That(_solver.RayLength, Is.EqualTo(1f));
        }

        [Test]
        public void TheWeightMovesAtTheBlendSpeed()
        {
            Assert.That(_solver.StepWeight(0f, 1f, 0.05f), Is.EqualTo(0.4f).Within(_tolerance));
            Assert.That(_solver.StepWeight(0.9f, 1f, 0.05f), Is.EqualTo(1f));
            Assert.That(_solver.StepWeight(1f, 0f, 0.1f), Is.EqualTo(0.2f).Within(_tolerance));
            Assert.That(_solver.StepWeight(0.5f, 0.5f, 0.1f), Is.EqualTo(0.5f));
        }

        [Test]
        public void InvalidValuesAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new FootGroundSolver(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootGroundHit(Vector3.Zero, Vector3.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FootGroundHit(new Vector3(float.NaN, 0f, 0f), Vector3.UnitY));
            Assert.Throws<ArgumentOutOfRangeException>(() => _solver.Solve(0f, _leftFoot, FootGroundHit.None, _rightFoot, FootGroundHit.None, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _solver.Solve(float.NaN, _leftFoot, FootGroundHit.None, _rightFoot, FootGroundHit.None, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _solver.StepWeight(0f, 1f, -0.1f));
        }

        private static FootGroundHit Flat(Vector3 foot, float height)
        {
            return new FootGroundHit(new Vector3(foot.X, height, foot.Z), Vector3.UnitY);
        }

        private static Vector3 SlopeNormal(float degrees)
        {
            var radians = degrees * Math.PI / 180.0;
            return new Vector3(0f, (float)Math.Cos(radians), (float)Math.Sin(radians));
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

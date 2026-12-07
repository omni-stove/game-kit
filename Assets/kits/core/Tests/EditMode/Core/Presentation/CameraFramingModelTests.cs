using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFramingModelTests
    {
        private const float _fov = 60f;
        private const float _aspect = 16f / 9f;
        private const float _tolerance = 1e-4f;

        private static readonly Vector3 _forward = Vector3.UnitZ;

        // CameraFramingModel と同じ float の丸め方で求め、端の上の点の見え方が丸めの差で食い違わないようにする。
        private static float TanY => (float)Math.Tan(_fov * 0.5f * (float)(Math.PI / 180.0)) * CameraFramingSpec.DefaultFitMargin;

        private static float TanX => TanY * _aspect;

        [Test]
        public void TheDefaultsAreTheArenaCameraValues()
        {
            var spec = CameraFramingSpec.Default;

            Assert.That(spec.Distance, Is.EqualTo(7f));
            Assert.That(spec.Height, Is.EqualTo(3f));
            Assert.That(spec.FitMargin, Is.EqualTo(0.8f));
            Assert.That(spec.PullStep, Is.EqualTo(0.25f));
            Assert.That(spec.MaxPullSteps, Is.EqualTo(64));
            Assert.That(spec.TargetHeight, Is.EqualTo(2f));
            Assert.That(CameraFramingModel.DefaultAspect, Is.EqualTo(16f / 9f));
        }

        [Test]
        public void WhenAllFitTheCameraSitsAtTheGivenDistanceAndHeightBehindOwn()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = Model().Frame(own, _forward, new[] { other }, _fov, _aspect);

            AssertVector(pose.Position, new Vector3(0f, 3f, -19f));
            var focus = (own + other + new Vector3(0f, 2f, 0f)) * 0.5f;
            Assert.That(Vector3.Dot(pose.Forward, Vector3.Normalize(focus - pose.Position)), Is.EqualTo(1f).Within(1e-5f), "looks at the middle of the two");
            Assert.That(pose.Fov, Is.EqualTo(_fov));
            AssertSeesAll(pose, own, other);
        }

        [Test]
        public void ItPullsBackKeepingTheAngleWhenATargetWouldLeaveTheView()
        {
            var own = Vector3.Zero;
            var other = new Vector3(1f, 30f, 0.5f);

            var pose = Model().Frame(own, _forward, new[] { other }, _fov, _aspect);

            var back = new Vector2(pose.Position.X, pose.Position.Z).Length();
            Assert.That(back, Is.GreaterThan(7f), "pulled further than the given distance");
            Assert.That(pose.Position.Y / back, Is.EqualTo(3f / 7f).Within(_tolerance), "the height grows with the distance");
            AssertSeesAll(pose, own, other);
        }

        [Test]
        public void ThreeTargetsAllFitInsideTheMarginOfTheScreen()
        {
            var own = new Vector3(0f, 0f, -4f);
            var targets = new[] { new Vector3(-20f, 0f, 6f), new Vector3(20f, 0f, 6f), new Vector3(0f, 0f, 14f) };

            var pose = Model().Frame(own, _forward, targets, _fov, _aspect);

            Assert.That(pose.Position.X, Is.EqualTo(0f).Within(_tolerance), "behind own, away from the middle of the targets");
            var back = own.Z - pose.Position.Z;
            Assert.That(back, Is.GreaterThan(CameraFramingSpec.DefaultDistance), "pulled further than the given distance");
            Assert.That(pose.Position.Y / back, Is.EqualTo(3f / 7f).Within(_tolerance));
            AssertSeesAll(pose, own, targets);

            // 1 段手前で止めると収まらないので、収まる最も近い段で止まっている。
            var steps = (int)Math.Round(((back / CameraFramingSpec.DefaultDistance) - 1f) / CameraFramingSpec.DefaultPullStep);
            Assert.That(steps, Is.GreaterThanOrEqualTo(1));
            var nearer = new CameraFramingModel(new CameraFramingSpec(maxPullSteps: steps - 1)).Frame(own, _forward, targets, _fov, _aspect);
            Assert.That(SeesAll(nearer, own, targets), Is.False);
        }

        [Test]
        public void WithoutPullStepsTheCameraStaysAtTheGivenPlaceEvenIfATargetIsLeftOut()
        {
            var own = new Vector3(0f, 0f, -4f);
            var targets = new[] { new Vector3(-20f, 0f, 6f), new Vector3(20f, 0f, 6f), new Vector3(0f, 0f, 14f) };

            var fixedPlace = new CameraFramingModel(new CameraFramingSpec(pullStep: 0f)).Frame(own, _forward, targets, _fov, _aspect);
            var noSteps = new CameraFramingModel(new CameraFramingSpec(maxPullSteps: 0)).Frame(own, _forward, targets, _fov, _aspect);

            AssertVector(fixedPlace.Position, new Vector3(0f, 3f, -11f));
            AssertVector(noSteps.Position, new Vector3(0f, 3f, -11f));
            Assert.That(SeesAll(fixedPlace, own, targets), Is.False);
        }

        [Test]
        public void TheCameraTurnsAroundWithTheBodies()
        {
            var own = new Vector3(5f, 0f, 0f);
            var other = new Vector3(-5f, 0f, 0f);

            var pose = Model().Frame(own, -Vector3.UnitX, new[] { other }, _fov, _aspect);

            AssertVector(pose.Position, new Vector3(12f, 3f, 0f));
            AssertSeesAll(pose, own, other);
        }

        [Test]
        public void TargetsAroundOwnFallBackToBehindTheFacing()
        {
            var at = new Vector3(2f, 0f, 2f);

            var pose = Model().Frame(at, Vector3.UnitX, new[] { at }, _fov, _aspect);

            Assert.That(pose.Position.X, Is.LessThan(at.X), "behind a body facing +x");
            Assert.That(pose.Position.Z, Is.EqualTo(at.Z).Within(_tolerance));

            var noFacing = Model().Frame(at, Vector3.Zero, new[] { at }, _fov, _aspect);
            Assert.That(noFacing.Position.Z, Is.LessThan(at.Z), "with no facing either, the camera goes to -z");

            var balanced = Model().Frame(at, Vector3.UnitX, new[] { at + new Vector3(0f, 0f, 3f), at - new Vector3(0f, 0f, 3f) }, _fov, _aspect);
            Assert.That(balanced.Position.X, Is.LessThan(at.X), "targets whose middle is own also fall back to the facing");
        }

        [Test]
        public void WithNoTargetsOwnIsFramedFromBehindTheFacing()
        {
            var own = new Vector3(1f, 0f, 1f);

            var pose = Model().Frame(own, Vector3.UnitZ, Array.Empty<Vector3>(), _fov, _aspect);

            AssertVector(pose.Position, new Vector3(1f, 3f, -6f));
            AssertSeesAll(pose, own);
        }

        [Test]
        public void TheCameraStaysInsideTheArea()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = Model().Frame(own, _forward, new[] { other }, _fov, _aspect, 10f, 15f);

            Assert.That(pose.Position.Z, Is.EqualTo(-15f).Within(_tolerance), "held at the back wall rather than behind it");
            Assert.That(Math.Abs(pose.Position.X), Is.LessThanOrEqualTo(10f));
            AssertSeesAll(pose, own, other);
        }

        [Test]
        public void AnUnknownAspectFallsBackToTheDefault()
        {
            var own = new Vector3(0f, 0f, -12f);
            var targets = new[] { new Vector3(0f, 0f, 12f) };
            var model = Model();

            var expected = model.Frame(own, _forward, targets, _fov, CameraFramingModel.DefaultAspect).Position;

            Assert.That(model.Frame(own, _forward, targets, _fov, 0f).Position, Is.EqualTo(expected));
            Assert.That(model.Frame(own, _forward, targets, _fov, float.NaN).Position, Is.EqualTo(expected));
            Assert.That(model.Frame(own, _forward, targets, _fov, float.PositiveInfinity).Position, Is.EqualTo(expected));
        }

        [Test]
        public void ATighterMarginPullsTheCameraFurtherBack()
        {
            var own = new Vector3(0f, 0f, -12f);
            var targets = new[] { new Vector3(0f, 0f, 12f) };

            var loose = new CameraFramingModel(new CameraFramingSpec(fitMargin: 1f)).Frame(own, _forward, targets, _fov, _aspect);
            var tight = new CameraFramingModel(new CameraFramingSpec(fitMargin: 0.3f)).Frame(own, _forward, targets, _fov, _aspect);

            Assert.That(Vector3.Distance(tight.Position, own), Is.GreaterThan(Vector3.Distance(loose.Position, own)));
        }

        [Test]
        public void SeesUsesThePoseFovAndTheFitMargin()
        {
            var pose = new CameraPose(Vector3.Zero, Quaternion.Identity, 90f);
            var model = new CameraFramingModel(new CameraFramingSpec(fitMargin: 0.5f));

            Assert.That(model.Sees(pose, new Vector3(0f, 2.4f, 5f), 1f), Is.True, "inside half of the half-height");
            Assert.That(model.Sees(pose, new Vector3(0f, 2.6f, 5f), 1f), Is.False);
            Assert.That(model.Sees(pose, new Vector3(4f, 0f, 5f), 2f), Is.True);
            Assert.That(model.Sees(pose, new Vector3(4f, 0f, 5f), 1f), Is.False);
            Assert.That(model.Sees(pose, new Vector3(4f, 0f, 5f), float.NaN), Is.True, "an unknown aspect is the default");
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Sees(new CameraPose(Vector3.Zero, Quaternion.Identity, 0f), Vector3.UnitZ, 1f));
        }

        [Test]
        public void APointBehindOrOutsideTheAnglesIsNotSeen()
        {
            var pose = new CameraPose(Vector3.Zero, Quaternion.Identity, _fov);

            Assert.That(CameraFramingModel.Sees(pose, new Vector3(0f, 0f, 5f), 1f, 1f), Is.True);
            Assert.That(CameraFramingModel.Sees(pose, new Vector3(5f, 0f, 5f), 1f, 1f), Is.True, "on the edge counts as seen");
            Assert.That(CameraFramingModel.Sees(pose, new Vector3(5.1f, 0f, 5f), 1f, 1f), Is.False);
            Assert.That(CameraFramingModel.Sees(pose, new Vector3(0f, 6f, 5f), 1f, 1f), Is.False);
            Assert.That(CameraFramingModel.Sees(pose, new Vector3(0f, 0f, -5f), 1f, 1f), Is.False, "behind the camera");
        }

        [Test]
        public void RefusesWhatItCannotFrame()
        {
            var model = Model();
            var targets = new[] { Vector3.One };

            Assert.Throws<ArgumentNullException>(() => new CameraFramingModel(null));
            Assert.Throws<ArgumentNullException>(() => model.Frame(Vector3.Zero, _forward, null, _fov, _aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Frame(new Vector3(float.NaN, 0f, 0f), _forward, targets, _fov, _aspect));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => model.Frame(Vector3.Zero, _forward, new[] { Vector3.One, new Vector3(0f, float.PositiveInfinity, 0f) }, _fov, _aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Frame(Vector3.Zero, _forward, targets, 0f, _aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Frame(Vector3.Zero, _forward, targets, 180f, _aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Frame(Vector3.Zero, _forward, targets, float.NaN, _aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Frame(Vector3.Zero, _forward, targets, _fov, _aspect, -1f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Frame(Vector3.Zero, _forward, targets, _fov, _aspect, 10f, float.NaN));
            Assert.DoesNotThrow(() => model.Frame(Vector3.Zero, new Vector3(float.NaN, 0f, 0f), targets, _fov, _aspect));
        }

        [Test]
        public void TheSpecRefusesValuesItCannotFrameWith()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(distance: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(distance: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(height: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(height: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(fitMargin: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(fitMargin: 1.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(fitMargin: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(pullStep: -0.25f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(maxPullSteps: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFramingSpec(targetHeight: -2f));
            Assert.DoesNotThrow(() => new CameraFramingSpec(height: 0f, fitMargin: 1f, pullStep: 0f, maxPullSteps: 0, targetHeight: 0f));
        }

        private static CameraFramingModel Model()
        {
            return new CameraFramingModel(CameraFramingSpec.Default);
        }

        private static bool SeesAll(CameraPose pose, Vector3 own, IReadOnlyList<Vector3> targets)
        {
            var up = new Vector3(0f, CameraFramingSpec.DefaultTargetHeight, 0f);
            if (!CameraFramingModel.Sees(pose, own, TanX, TanY) || !CameraFramingModel.Sees(pose, own + up, TanX, TanY))
            {
                return false;
            }

            foreach (var target in targets)
            {
                if (!CameraFramingModel.Sees(pose, target, TanX, TanY) || !CameraFramingModel.Sees(pose, target + up, TanX, TanY))
                {
                    return false;
                }
            }

            return true;
        }

        private static void AssertSeesAll(CameraPose pose, Vector3 own, params Vector3[] targets)
        {
            var up = new Vector3(0f, CameraFramingSpec.DefaultTargetHeight, 0f);
            Assert.That(CameraFramingModel.Sees(pose, own, TanX, TanY), Is.True, "own feet");
            Assert.That(CameraFramingModel.Sees(pose, own + up, TanX, TanY), Is.True, "own head");
            for (var i = 0; i < targets.Length; i++)
            {
                Assert.That(CameraFramingModel.Sees(pose, targets[i], TanX, TanY), Is.True, "target " + i + " feet");
                Assert.That(CameraFramingModel.Sees(pose, targets[i] + up, TanX, TanY), Is.True, "target " + i + " head");
            }
        }

        private static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance), "x");
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance), "y");
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance), "z");
        }
    }
}

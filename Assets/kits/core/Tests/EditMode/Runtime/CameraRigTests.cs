using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using NumericsVector3 = System.Numerics.Vector3;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では LateUpdate が走らないので、CameraRig.Tick を直接呼ぶ。core には Resources/Tuning/camera-* を置かない前提で既定値を確かめる。
    public sealed class CameraRigTests
    {
        private const float _tolerance = 1e-3f;
        private const float _cameraFov = 50f;
        private const string _bothMissing =
            "[CameraRig] no tuning JSON in the field or at Resources/Tuning/camera-follow, Resources/Tuning/camera-feel; using the built-in defaults";

        private static readonly Vector3 _offset = new Vector3(0f, 0f, -5f);
        private static readonly Vector3 _targetStart = new Vector3(1f, 2f, 3f);

        private readonly List<Object> _created = new List<Object>();

        private Camera _camera;
        private CameraRig _rig;
        private Transform _target;

        [SetUp]
        public void SetUp()
        {
            var cameraObject = Create("RigCamera");
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = _cameraFov;
            _rig = cameraObject.AddComponent<CameraRig>();
            _rig.Offset = _offset;

            _target = Create("RigTarget").transform;
            _target.position = _targetStart;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void WithoutDataTheRigRunsOnTheDefaultsAndWarnsOnce()
        {
            LogAssert.Expect(LogType.Warning, _bothMissing);
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning follow=built-in defaults feel=built-in defaults");

            Assert.That(_rig.FollowSpec.HalfLifeSeconds, Is.EqualTo(CameraFollowSpec.DefaultHalfLifeSeconds));
            Assert.That(_rig.FollowSpec.LookaheadSeconds, Is.EqualTo(CameraFollowSpec.DefaultLookaheadSeconds));
            Assert.That(_rig.FollowSpec.MaxLagDistance, Is.EqualTo(CameraFollowSpec.DefaultMaxLagDistance));
            Assert.That(_rig.FeelSpec.MaxFovBoost, Is.EqualTo(CameraFeelSpec.DefaultMaxFovBoost));
            Assert.That(_rig.FeelSpec.MaxRoll, Is.EqualTo(CameraFeelSpec.DefaultMaxRoll));
            Assert.That(_rig.FeelSpec.MaxPunch, Is.EqualTo(CameraFeelSpec.DefaultMaxPunch));
            Assert.That(_rig.FollowSource, Is.EqualTo(CameraRig.DefaultsSource));
            Assert.That(_rig.FeelSource, Is.EqualTo(CameraRig.DefaultsSource));
            Assert.That(CameraRig.DefaultOffset, Is.EqualTo(new Vector3(0f, 3f, -6f)));

            // 読み直しても、data が無いという警告は 2 度目を出さない。
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning follow=built-in defaults feel=built-in defaults");
            _rig.FollowTuning = null;
            Assert.That(_rig.FollowSpec.HalfLifeSeconds, Is.EqualTo(CameraFollowSpec.DefaultHalfLifeSeconds));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheFieldJsonIsReadAndItsSourceIsLogged()
        {
            LogAssert.Expect(LogType.Warning, "[CameraRig] no tuning JSON in the field or at Resources/Tuning/camera-feel; using the built-in defaults");
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning follow='FastFollow' feel=built-in defaults");

            _rig.FollowTuning = Json("FastFollow", "{\"halfLifeSeconds\": 0, \"lookaheadSeconds\": 0}");

            Assert.That(_rig.FollowSpec.HalfLifeSeconds, Is.EqualTo(0f));
            Assert.That(_rig.FollowSpec.LookaheadSeconds, Is.EqualTo(0f));
            Assert.That(_rig.FollowSpec.MaxLagDistance, Is.EqualTo(CameraFollowSpec.DefaultMaxLagDistance));
            Assert.That(_rig.FollowSource, Is.EqualTo("'FastFollow'"));
        }

        [Test]
        public void RejectedJsonFallsBackToTheDefaults()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[CameraRig\] .*; using the built-in defaults$"));

            _rig.FollowTuning = Json("BrokenFollow", "{\"halfLifeSeconds\": -1}");

            Assert.That(_rig.FollowSpec.HalfLifeSeconds, Is.EqualTo(CameraFollowSpec.DefaultHalfLifeSeconds));
            Assert.That(_rig.FollowSource, Is.EqualTo(CameraRig.DefaultsSource));
        }

        [Test]
        public void TheFirstCaptureIsLoggedAndPlacesTheCameraAtTheOffsetLookingAtTheTarget()
        {
            LogAssert.Expect(LogType.Log, "[CameraRig] following target at (1, 2, 3) camera='RigCamera'");

            _rig.Follow(_target);
            Assert.That(_rig.HasTarget, Is.True);
            _rig.Tick(0.02f);

            AssertVector(_camera.transform.position, new Vector3(1f, 2f, -2f));
            AssertVector(_camera.transform.forward, Vector3.forward);
            Assert.That(_camera.fieldOfView, Is.EqualTo(_cameraFov).Within(_tolerance));
        }

        [Test]
        public void TheCameraLagsBehindAMovingTargetAndCatchesUpWhenItStops()
        {
            _rig.Follow(_target);
            _rig.Tick(0.02f);

            _target.position = new Vector3(5f, 2f, 3f);
            _rig.Tick(0.1f);

            var lagging = _camera.transform.position.x;
            Assert.That(lagging, Is.GreaterThan(1f));
            Assert.That(lagging, Is.LessThan(5f));

            for (var i = 0; i < 100; i++)
            {
                _rig.Tick(0.05f);
            }

            AssertVector(_camera.transform.position, new Vector3(5f, 2f, -2f));
            AssertVector(_rig.Focus, new Vector3(5f, 2f, 3f));
        }

        [Test]
        public void WhileSuspendedTheCameraIsLeftAlone()
        {
            _rig.Follow(_target);
            _rig.Tick(0.02f);

            _rig.Suspend(true);
            Assert.That(_rig.IsSuspended, Is.True);
            _camera.transform.SetPositionAndRotation(new Vector3(9f, 9f, 9f), Quaternion.Euler(0f, 45f, 0f));
            _camera.fieldOfView = 70f;
            _target.position = new Vector3(5f, 2f, 3f);
            for (var i = 0; i < 10; i++)
            {
                _rig.Tick(0.05f);
            }

            AssertVector(_camera.transform.position, new Vector3(9f, 9f, 9f));
            Assert.That(Quaternion.Angle(_camera.transform.rotation, Quaternion.Euler(0f, 45f, 0f)), Is.LessThan(_tolerance));
            Assert.That(_camera.fieldOfView, Is.EqualTo(70f));
            Assert.That(_rig.Snap(), Is.True);
            AssertVector(_camera.transform.position, new Vector3(9f, 9f, 9f));

            _rig.Suspend(false);
            _rig.Tick(0.05f);

            AssertVector(_camera.transform.position, new Vector3(5f, 2f, -2f));
            Assert.That(_camera.fieldOfView, Is.EqualTo(_cameraFov).Within(_tolerance));
        }

        [Test]
        public void WithMotionScaleZeroTheFovAndRollStayAtTheBase()
        {
            _rig.Accessibility = AccessibilitySettings.Default
                .WithReduceMotion(true)
                .With(AccessibilityValue.ReducedMotionScale, 0);
            Assert.That(_rig.Accessibility.MotionScale, Is.EqualTo(0f));

            RunFast();

            Assert.That(_camera.fieldOfView, Is.EqualTo(_cameraFov));
            Assert.That(Mathf.DeltaAngle(0f, _camera.transform.eulerAngles.z), Is.EqualTo(0f).Within(_tolerance));
            Assert.That(Quaternion.Angle(_camera.transform.rotation, Quaternion.LookRotation(-_offset)), Is.LessThan(_tolerance));
            Assert.That(_rig.Feel.IsZero, Is.True);
        }

        [Test]
        public void WithFullMotionTheFovWidensAndTheCameraRolls()
        {
            Assert.That(_rig.Accessibility.MotionScale, Is.EqualTo(1f));

            RunFast();

            Assert.That(_camera.fieldOfView, Is.GreaterThan(_cameraFov + CameraFeelSpec.DefaultMaxFovBoost - 0.5f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, _camera.transform.eulerAngles.z)), Is.GreaterThan(CameraFeelSpec.DefaultMaxRoll - 0.5f));
        }

        [Test]
        public void SnapAndPunchAreLogged()
        {
            Assert.That(_rig.Snap(), Is.False);

            _rig.Follow(_target);
            _rig.Tick(0.02f);
            _target.position = new Vector3(4f, 5f, 6f);

            LogAssert.Expect(LogType.Log, "[CameraRig] snapped to (4, 5, 6)");
            Assert.That(_rig.Snap(), Is.True);
            AssertVector(_camera.transform.position, new Vector3(4f, 5f, 1f));

            LogAssert.Expect(LogType.Log, "[CameraRig] punch direction=(1, 0, 0) strength=2");
            _rig.Punch(Vector3.right, 2f);
            _rig.Tick(0.02f);

            Assert.That(_rig.Feel.RotationOffset.X, Is.GreaterThan(0f));
            Assert.That(Quaternion.Angle(_camera.transform.rotation, Quaternion.LookRotation(-_offset)), Is.GreaterThan(0.1f));
        }

        [Test]
        public void ABaseFovSetBeforeTheFirstTickIsKept()
        {
            LogAssert.Expect(LogType.Warning, _bothMissing);
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning follow=built-in defaults feel=built-in defaults");
            LogAssert.Expect(LogType.Log, "[CameraRig] following target at (1, 2, 3) camera='RigCamera'");

            _rig.BaseFov = 70f;
            _rig.Follow(_target);
            _rig.Tick(0.02f);

            Assert.That(_rig.BaseFov, Is.EqualTo(70f));
            Assert.That(_camera.fieldOfView, Is.EqualTo(70f).Within(_tolerance));
        }

        [Test]
        public void SnapWithANonFiniteTargetReturnsFalseWithoutThrowing()
        {
            LogAssert.Expect(LogType.Warning, _bothMissing);
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning follow=built-in defaults feel=built-in defaults");

            _rig.Follow(() => new NumericsVector3(float.NaN, 0f, 0f));

            Assert.That(_rig.Snap(), Is.False);
        }

        [Test]
        public void ADestroyedTargetStopsTheFollowAndLeavesTheCamera()
        {
            _rig.Follow(_target);
            _rig.Tick(0.02f);
            var placed = _camera.transform.position;

            Object.DestroyImmediate(_target.gameObject);
            LogAssert.Expect(LogType.Warning, "[CameraRig] the followed target was destroyed; the camera stays where it is");
            _rig.Tick(0.02f);

            Assert.That(_rig.HasTarget, Is.False);
            AssertVector(_camera.transform.position, placed);
        }

        [Test]
        public void FollowGroupPullsBackUntilOwnAndThreeTargetsAreInsideTheMargin()
        {
            var own = new NumericsVector3(0f, 0f, -4f);
            var targets = new[] { new NumericsVector3(-20f, 0f, 6f), new NumericsVector3(20f, 0f, 6f), new NumericsVector3(0f, 0f, 14f) };
            _camera.aspect = 16f / 9f;
            LogAssert.Expect(LogType.Warning, "[CameraRig] no tuning JSON in the field or at Resources/Tuning/camera-framing; using the built-in defaults");
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning framing=built-in defaults");
            LogAssert.Expect(LogType.Log, "[CameraRig] framing own at (0, 0, -4) with 3 targets camera='RigCamera'");

            _rig.FollowGroup(() => own, () => targets);
            Assert.That(_rig.FollowsGroup, Is.True);
            Assert.That(_rig.HasTarget, Is.True);
            _rig.Tick(0.02f);

            var model = new CameraFramingModel(CameraFramingSpec.Default);
            var expected = model.Frame(own, NumericsVector3.UnitZ, targets, _cameraFov, _camera.aspect);
            AssertVector(_camera.transform.position, expected.Position.ToUnity());
            Assert.That(Quaternion.Angle(_camera.transform.rotation, expected.Rotation.ToUnity()), Is.LessThan(0.01f));
            Assert.That(_camera.fieldOfView, Is.EqualTo(_cameraFov).Within(_tolerance));
            Assert.That(own.Z - _camera.transform.position.z, Is.GreaterThan(CameraFramingSpec.DefaultDistance), "pulled further than the given distance");
            Assert.That(_rig.FramingSpec.FitMargin, Is.EqualTo(CameraFramingSpec.DefaultFitMargin));
            Assert.That(_rig.FramingSource, Is.EqualTo(CameraRig.DefaultsSource));

            var pose = new CameraPose(_camera.transform.position.ToNumerics(), _camera.transform.rotation.ToNumerics(), _camera.fieldOfView);
            var up = new NumericsVector3(0f, CameraFramingSpec.DefaultTargetHeight, 0f);
            Assert.That(model.Sees(pose, own, _camera.aspect), Is.True, "own feet");
            Assert.That(model.Sees(pose, own + up, _camera.aspect), Is.True, "own head");
            for (var i = 0; i < targets.Length; i++)
            {
                Assert.That(model.Sees(pose, targets[i], _camera.aspect), Is.True, "target " + i + " feet");
                Assert.That(model.Sees(pose, targets[i] + up, _camera.aspect), Is.True, "target " + i + " head");
            }
        }

        [Test]
        public void FollowGroupReadsTheFramingJsonAndKeepsTheCameraInsideTheArea()
        {
            var own = new NumericsVector3(0f, 0f, -12f);
            var targets = new[] { new NumericsVector3(0f, 0f, 12f) };
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning framing='WideFraming'");

            _rig.FramingTuning = Json("WideFraming", "{\"distance\": 4, \"height\": 2, \"targetHeight\": 1}");
            _rig.FollowGroup(() => own, () => targets, null, 10f, 14f);
            _rig.Tick(0.02f);

            Assert.That(_rig.FramingSource, Is.EqualTo("'WideFraming'"));
            Assert.That(_rig.FramingSpec.Distance, Is.EqualTo(4f));
            var expected = new CameraFramingModel(_rig.FramingSpec).Frame(own, NumericsVector3.UnitZ, targets, _cameraFov, _camera.aspect, 10f, 14f);
            AssertVector(_camera.transform.position, expected.Position.ToUnity());
            Assert.That(_camera.transform.position.z, Is.GreaterThanOrEqualTo(-14f - _tolerance));
        }

        [Test]
        public void AFramingGivenInCodeIsUsedInsteadOfTheJsonUntilTheJsonIsSetAgain()
        {
            var own = new NumericsVector3(0f, 0f, -2f);
            var targets = new[] { new NumericsVector3(0f, 0f, 2f) };
            var given = new CameraFramingSpec(distance: 9f, height: 4f, fitMargin: 0.5f, targetHeight: 1.5f);
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning framing=given in code");

            _rig.UseFraming(given);
            _rig.FollowGroup(() => own, () => targets);
            _rig.Tick(0.02f);

            Assert.That(_rig.FramingSource, Is.EqualTo(CameraRig.GivenSource));
            Assert.That(_rig.FramingSpec, Is.SameAs(given));
            var expected = new CameraFramingModel(given).Frame(own, NumericsVector3.UnitZ, targets, _cameraFov, _camera.aspect);
            AssertVector(_camera.transform.position, expected.Position.ToUnity());

            _rig.FramingTuning = Json("WideFraming", "{\"distance\": 4}");
            Assert.That(_rig.FramingSpec.Distance, Is.EqualTo(4f), "setting the JSON again reads the JSON");
            Assert.Throws<System.ArgumentNullException>(() => _rig.UseFraming(null));
        }

        [Test]
        public void AFollowGivenInCodeIsUsedInsteadOfTheJsonUntilTheJsonIsSetAgain()
        {
            var given = new CameraFollowSpec(halfLifeSeconds: 0f, lookaheadSeconds: 0f);
            LogAssert.Expect(LogType.Log, "[CameraRig] tuning follow=given in code");

            _rig.UseFollow(given);
            _rig.Follow(_target);
            _rig.Tick(0.02f);
            _target.position = new Vector3(5f, 2f, 3f);
            _rig.Tick(0.1f);

            Assert.That(_rig.FollowSource, Is.EqualTo(CameraRig.GivenSource));
            Assert.That(_rig.FollowSpec, Is.SameAs(given));
            AssertVector(_camera.transform.position, new Vector3(5f, 2f, -2f));

            _rig.FollowTuning = Json("SlowFollow", "{\"halfLifeSeconds\": 1}");
            Assert.That(_rig.FollowSpec.HalfLifeSeconds, Is.EqualTo(1f), "setting the JSON again reads the JSON");
            Assert.Throws<System.ArgumentNullException>(() => _rig.UseFollow(null));
        }

        [Test]
        public void FollowGroupWithOneOtherThatFitsSitsAtTheGivenDistanceAndHeightBehindTheOwnBody()
        {
            var own = new NumericsVector3(0f, 0f, -12f);
            var targets = new[] { new NumericsVector3(0f, 0f, 12f) };
            _camera.aspect = 16f / 9f;
            _camera.fieldOfView = 60f;
            _rig.BaseFov = 60f;

            _rig.UseFraming(new CameraFramingSpec(distance: 7f, height: 3f, fitMargin: 0.8f, targetHeight: 2f));
            _rig.FollowGroup(() => own, () => targets);
            _rig.Tick(0.02f);

            AssertVector(_camera.transform.position, new Vector3(0f, 3f, -19f));
            var focus = new Vector3(0f, 1f, 0f);
            Assert.That(Vector3.Angle(_camera.transform.forward, focus - _camera.transform.position), Is.LessThan(0.01f), "looks at the middle of the two");
        }

        [Test]
        public void FollowGroupLeavesTheCameraWhileATargetIsNotFiniteAndFollowGoesBackToOnePoint()
        {
            var targets = new[] { new NumericsVector3(0f, 0f, 12f) };
            _rig.FollowGroup(() => NumericsVector3.Zero, () => targets);
            _rig.Tick(0.02f);
            var placed = _camera.transform.position;

            targets[0] = new NumericsVector3(float.NaN, 0f, 0f);
            _rig.Tick(0.02f);
            AssertVector(_camera.transform.position, placed);

            _rig.Follow(_target);
            Assert.That(_rig.FollowsGroup, Is.False);
            _rig.Tick(0.02f);
            AssertVector(_camera.transform.position, _targetStart + _offset);

            _rig.FollowGroup(() => NumericsVector3.Zero, () => null);
            _rig.Unfollow();
            Assert.That(_rig.FollowsGroup, Is.False);
            Assert.That(_rig.HasTarget, Is.False);
        }

        [Test]
        public void FollowGroupRefusesWhatItCannotFrame()
        {
            Assert.Throws<System.ArgumentNullException>(() => _rig.FollowGroup(null, () => new NumericsVector3[0]));
            Assert.Throws<System.ArgumentNullException>(() => _rig.FollowGroup(() => NumericsVector3.Zero, null));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => _rig.FollowGroup(() => NumericsVector3.Zero, () => new NumericsVector3[0], null, -1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => _rig.FollowGroup(() => NumericsVector3.Zero, () => new NumericsVector3[0], null, 10f, float.NaN));
            Assert.That(_rig.FollowsGroup, Is.False);
        }

        [Test]
        public void LogLinesKeepTheirShape()
        {
            Assert.That(CameraRig.LogTag, Is.EqualTo("[CameraRig]"));
            Assert.That(
                CameraRigLog.Tuning("Resources/Tuning/camera-follow", "'Feel'"),
                Is.EqualTo("[CameraRig] tuning follow=Resources/Tuning/camera-follow feel='Feel'"));
            Assert.That(
                CameraRigLog.MissingTuning(new[] { CameraFollowJson.ResourcePath, CameraFeelJson.ResourcePath }),
                Is.EqualTo(_bothMissing));
            Assert.That(
                CameraRigLog.Acquired(new Vector3(1.5f, -2f, 0.125f), "Main"),
                Is.EqualTo("[CameraRig] following target at (1.5, -2, 0.125) camera='Main'"));
            Assert.That(CameraRigLog.Snapped(new Vector3(1f, 2f, 3f)), Is.EqualTo("[CameraRig] snapped to (1, 2, 3)"));
            Assert.That(CameraRigLog.FramingTuning("'Wide'"), Is.EqualTo("[CameraRig] tuning framing='Wide'"));
            Assert.That(
                CameraRigLog.GroupAcquired(new Vector3(0f, 0f, -4f), 3, "Main"),
                Is.EqualTo("[CameraRig] framing own at (0, 0, -4) with 3 targets camera='Main'"));
            Assert.That(
                CameraRigLog.Punched(new Vector3(0f, 1f, 0f), 0.25f),
                Is.EqualTo("[CameraRig] punch direction=(0, 1, 0) strength=0.25"));
        }

        // 速く横へ動き、曲がりながら接地して歩く目標を 1.5 秒追う。
        private void RunFast()
        {
            var x = 0f;
            _rig.Follow(() => new NumericsVector3(x, 0f, 0f), () => new CameraFeelInput(20f, 6f, 180f, true, 0.25f));
            for (var i = 0; i < 30; i++)
            {
                x += 1f;
                _rig.Tick(0.05f);
            }
        }

        private TextAsset Json(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _created.Add(asset);
            return asset;
        }

        private GameObject Create(string name)
        {
            var created = new GameObject(name);
            _created.Add(created);
            return created;
        }

        private static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(_tolerance), "x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(_tolerance), "y");
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(_tolerance), "z");
        }
    }
}

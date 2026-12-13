using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class FaceCameraTests
    {
        private const float _toleranceDegrees = 0.01f;

        private static readonly Quaternion _start = Quaternion.Euler(0f, 123f, 0f);

        private GameObject _camera;
        private GameObject _cube;
        private FaceCamera _face;

        [SetUp]
        public void SetUp()
        {
            _camera = new GameObject("Camera", typeof(Camera));
            _camera.transform.SetPositionAndRotation(new Vector3(0f, 5f, -5f), Quaternion.Euler(45f, 30f, 10f));
            _cube = new GameObject("Cube");
            _cube.transform.rotation = _start;
            _face = _cube.AddComponent<FaceCamera>();
            _face.Camera = _camera.GetComponent<Camera>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cube);
            Object.DestroyImmediate(_camera);
        }

        [Test]
        public void YAxisTurnsOnlyAboutUp()
        {
            _face.Facing = CameraFacing.YAxis;

            _face.Apply();

            Assert.That(Vector3.Angle(_cube.transform.up, Vector3.up), Is.LessThan(_toleranceDegrees));
            var flat = Vector3.ProjectOnPlane(_camera.transform.forward, Vector3.up).normalized;
            Assert.That(Vector3.Angle(_cube.transform.forward, flat), Is.LessThan(_toleranceDegrees));
        }

        [Test]
        public void MatchCameraTakesTheCameraRotation()
        {
            _face.Facing = CameraFacing.MatchCamera;

            _face.Apply();

            Assert.That(Quaternion.Angle(_cube.transform.rotation, _camera.transform.rotation), Is.LessThan(_toleranceDegrees));
        }

        [Test]
        public void NoneLeavesTheRotationAlone()
        {
            _face.Facing = CameraFacing.None;

            _face.Apply();

            Assert.That(Quaternion.Angle(_cube.transform.rotation, _start), Is.LessThan(_toleranceDegrees));
        }

        [Test]
        public void WithoutACameraTheRotationIsKept()
        {
            _face.Facing = CameraFacing.MatchCamera;
            _face.Camera = null;
            _camera.tag = "Untagged";
            Assume.That(Camera.main, Is.Null, "another main camera is in the open scene");

            _face.Apply();

            Assert.That(Quaternion.Angle(_cube.transform.rotation, _start), Is.LessThan(_toleranceDegrees));
        }

        [Test]
        public void AnEmptyReferenceUsesTheMainCamera()
        {
            _face.Facing = CameraFacing.MatchCamera;
            _face.Camera = null;
            _camera.tag = "MainCamera";
            Assume.That(Camera.main, Is.SameAs(_camera.GetComponent<Camera>()), "another main camera is in the open scene");

            _face.Apply();

            Assert.That(Quaternion.Angle(_cube.transform.rotation, _camera.transform.rotation), Is.LessThan(_toleranceDegrees));
        }
    }
}

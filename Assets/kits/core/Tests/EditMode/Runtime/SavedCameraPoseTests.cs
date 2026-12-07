using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SavedCameraPoseTests
    {
        private const float Tolerance = 1e-4f;

        private GameObject _parent;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("SavedCameraPoseParent");
            _parent.transform.position = new Vector3(10f, 0f, 0f);
            var cameraObject = new GameObject("SavedCameraPoseCamera");
            cameraObject.transform.SetParent(_parent.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 2f, -5f);
            cameraObject.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = 55f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent);
        }

        [Test]
        public void RestorePutsTheCameraBackOnItsParentWithItsFov()
        {
            var saved = SavedCameraPose.Save(_camera);
            Assert.That(saved.IsSaved, Is.True);
            Assert.That(System.Numerics.Vector3.Distance(saved.Pose.Position, new System.Numerics.Vector3(10f, 2f, -5f)), Is.LessThan(Tolerance));
            Assert.That(saved.Pose.Fov, Is.EqualTo(55f));

            SavedCameraPose.Write(_camera, new CameraPose(new System.Numerics.Vector3(0f, 9f, 0f), System.Numerics.Quaternion.Identity, 30f));
            Assert.That(Vector3.Distance(_camera.transform.position, new Vector3(0f, 9f, 0f)), Is.LessThan(Tolerance));
            Assert.That(_camera.fieldOfView, Is.EqualTo(30f));

            // 流している間に親が動いても、戻すのは親に付いたままの元の位置にする。
            _parent.transform.position = new Vector3(20f, 0f, 0f);
            saved.Restore(_camera);

            Assert.That(Vector3.Distance(_camera.transform.localPosition, new Vector3(0f, 2f, -5f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(_camera.transform.position, new Vector3(20f, 2f, -5f)), Is.LessThan(Tolerance));
            Assert.That(Quaternion.Angle(_camera.transform.localRotation, Quaternion.Euler(15f, 0f, 0f)), Is.LessThan(0.01f));
            Assert.That(_camera.fieldOfView, Is.EqualTo(55f));
        }

        [Test]
        public void ReadGivesTheWorldPose()
        {
            var pose = SavedCameraPose.Read(_camera);

            Assert.That(System.Numerics.Vector3.Distance(pose.Position, new System.Numerics.Vector3(10f, 2f, -5f)), Is.LessThan(Tolerance));
            Assert.That(pose.Fov, Is.EqualTo(55f));
        }

        [Test]
        public void NothingSavedCannotBeRestoredAndACameraIsRequired()
        {
            Assert.That(default(SavedCameraPose).IsSaved, Is.False);
            Assert.Throws<InvalidOperationException>(() => default(SavedCameraPose).Restore(_camera));
            Assert.Throws<ArgumentNullException>(() => SavedCameraPose.Save(null));
            Assert.Throws<ArgumentNullException>(() => SavedCameraPose.Read(null));
            Assert.Throws<ArgumentNullException>(() => SavedCameraPose.Write(null, default));
            Assert.Throws<ArgumentNullException>(() => SavedCameraPose.Save(_camera).Restore(null));
        }
    }
}

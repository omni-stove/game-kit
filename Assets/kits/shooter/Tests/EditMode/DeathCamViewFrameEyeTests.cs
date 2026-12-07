using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class DeathCamViewFrameEyeTests
    {
        private static readonly Vector3 _cameraLocalPosition = new Vector3(0f, 1.6f, 0f);

        private readonly List<Object> _objects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _objects.Count - 1; i >= 0; i--)
            {
                if (_objects[i] != null)
                {
                    Object.DestroyImmediate(_objects[i]);
                }
            }

            _objects.Clear();
        }

        [Test]
        public void TheCameraSitsAtTheEyeFacingTheYawAndGoesBackOnRestore()
        {
            var camera = Player(out var player);
            var view = new DeathCamView(player.transform, "test");
            view.Begin(camera.transform.position, 0f);

            view.FrameEye(new Vector3(4f, 2f, -3f), 90f);

            Assert.That(Vector3.Distance(camera.transform.position, new Vector3(4f, 2f, -3f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Dot(camera.transform.forward, Vector3.right), Is.GreaterThan(0.999f), "yaw 90 faces +X");
            Assert.That(Mathf.Abs(camera.transform.forward.y), Is.LessThan(1e-4f), "level, without the ally's pitch");
            Assert.That(view.IsFreeCamera, Is.False);

            view.Restore(true);

            Assert.That(Vector3.Distance(camera.transform.localPosition, _cameraLocalPosition), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity), Is.LessThan(1e-3f));
            Assert.That(DeathCamView.IsBorrowed(camera), Is.False);
        }

        [Test]
        public void FramingStopsAtTheLooksMaxPitch()
        {
            var camera = Player(out var player);
            var look = player.AddComponent<FirstPersonLook>();
            look.MaxPitch = 40f;
            look.PitchLimit = 20f;
            var view = new DeathCamView(player.transform, "test");
            view.Begin(camera.transform.position, 0f);

            // 倒れた目の真上から見下ろすので、限界まで下を向く。伏せの狭め (PitchLimit) は使わない。
            view.Frame(null, 0f, 0f);

            Assert.That(view.PitchLimit, Is.EqualTo(40f));
            Assert.That(Mathf.DeltaAngle(0f, camera.transform.eulerAngles.x), Is.EqualTo(40f).Within(1e-3f));
            view.Restore(true);
        }

        [Test]
        public void WithoutBorrowingTheCameraItDoesNothing()
        {
            var camera = Player(out var player);
            var view = new DeathCamView(player.transform, "test");

            view.FrameEye(new Vector3(4f, 2f, -3f), 90f);

            Assert.That(Vector3.Distance(camera.transform.localPosition, _cameraLocalPosition), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity), Is.LessThan(1e-3f));
        }

        [Test]
        public void TheInstallerHandsCoreTheShooterRig()
        {
            Player(out var player);

            Assert.That(new DeathCamView(player.transform, "test").Rig, Is.InstanceOf<ShooterCameraRig>());
        }

        [Test]
        public void WhileBorrowedTheLookInputIsSuspendedAndComesBackAfterwards()
        {
            Player(out var player);
            var look = player.AddComponent<FirstPersonLook>();
            var view = new DeathCamView(player.transform, "test");

            view.Begin(Vector3.zero, 0f);
            Assert.That(look.InputSuspended, Is.True, "the dead player's mouse must not turn the body");

            view.Restore(true);
            Assert.That(look.InputSuspended, Is.False);
        }

        [Test]
        public void TheShooterRigFallsBackToTheCoreWallCheckWithoutAViewRig()
        {
            Player(out var player);
            var rig = new ShooterCameraRig(player.transform);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _objects.Add(wall);
            wall.transform.position = new Vector3(0f, 1.6f, 3f);
            Physics.SyncTransforms();

            var moved = rig.ResolveFreeMove(new Vector3(0f, 1.6f, 0f), new Vector3(0f, 0f, 6f));

            Assert.That(moved.z, Is.LessThan(2.5f));
            Assert.That(rig.ShoulderOffset, Is.EqualTo(ViewRig.DefaultThirdPersonOffset));
        }

        private Camera Player(out GameObject player)
        {
            player = new GameObject("Player");
            _objects.Add(player);
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = _cameraLocalPosition;
            return cameraObject.AddComponent<Camera>();
        }
    }
}

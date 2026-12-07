using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // ゲームが ICameraBorrowRig を渡さないときの代役 (StandInCameraRig) で、借りる・戻す・壁で止めるを試す。
    public sealed class DeathCamViewTests
    {
        private static readonly Vector3 CameraLocalPosition = new Vector3(0f, 1.6f, 0f);

        private readonly List<GameObject> _objects = new List<GameObject>();
        private Func<Component, ICameraBorrowRig> _previousFactory;

        [SetUp]
        public void SetUp()
        {
            _previousFactory = DeathCamView.RigFactory;
            DeathCamView.ConfigureRig(null);
        }

        [TearDown]
        public void TearDown()
        {
            DeathCamView.ConfigureRig(_previousFactory);
            foreach (var go in _objects)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            _objects.Clear();
        }

        [Test]
        public void WithoutARigItBorrowsTheChildCameraAndPutsItBack()
        {
            var camera = Player(out var player);
            var view = new DeathCamView(player.transform, "test");

            Assert.That(view.Rig, Is.InstanceOf<StandInCameraRig>());
            Assert.That(DeathCamView.IsBorrowed(camera), Is.False);

            view.Begin(new Vector3(0f, 1.6f, 0f), 0f);
            view.FrameEye(new Vector3(3f, 2f, -1f), 90f);

            Assert.That(view.IsEngaged, Is.True);
            Assert.That(view.Camera, Is.SameAs(camera));
            Assert.That(DeathCamView.IsBorrowed(camera), Is.True);
            Assert.That(Vector3.Distance(camera.transform.position, new Vector3(3f, 2f, -1f)), Is.LessThan(1e-4f));

            view.Restore(true);

            Assert.That(DeathCamView.IsBorrowed(camera), Is.False);
            Assert.That(Vector3.Distance(camera.transform.localPosition, CameraLocalPosition), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity), Is.LessThan(1e-3f));
        }

        [Test]
        public void TheConfiguredRigIsUsedAndToldWhenToStopAndResume()
        {
            Player(out var player);
            var rig = new RecordingRig(new StandInCameraRig(player.transform));
            DeathCamView.ConfigureRig(owner => rig);
            var view = new DeathCamView(player.transform, "test");

            view.Begin(Vector3.zero, 0f, true);
            view.Restore(false);

            Assert.That(view.Rig, Is.SameAs(rig));
            Assert.That(rig.Calls, Is.EqualTo(new[] { "Suspend(True)", "Resume(False)" }));
        }

        [Test]
        public void AFactoryThatGivesNothingFallsBackToTheStandIn()
        {
            Player(out var player);
            DeathCamView.ConfigureRig(owner => null);

            Assert.That(new DeathCamView(player.transform, "test").Rig, Is.InstanceOf<StandInCameraRig>());
        }

        [Test]
        public void TheFreeCameraStopsBeforeAWall()
        {
            var camera = Player(out var player);
            Wall(new Vector3(0f, 1.6f, 3f));
            var view = new DeathCamView(player.transform, "test");
            view.Begin(new Vector3(0f, 1.6f, 0f), 0f);
            view.FrameEye(new Vector3(0f, 1.6f, 0f), 0f);

            // 6 m/s で 1 秒、壁 (z = 2.5 の面) を越える向きへ進める。
            view.MoveFree(new Vector2(0f, 1f), Vector2.zero, 6f, 1f);

            var z = camera.transform.position.z;
            Assert.That(z, Is.LessThan(2.5f - CameraWallCheck.DefaultRadius + 1e-3f), "the sphere stays in front of the wall");
            Assert.That(z, Is.GreaterThan(2f), "it still moves up to the wall");
            view.Restore(true);
        }

        [Test]
        public void TheBoomStopsBeforeAWallButIgnoresTheOwnersBody()
        {
            var camera = Player(out var player);
            player.AddComponent<CapsuleCollider>();
            Wall(new Vector3(0f, 3.1f, -2f));
            Physics.SyncTransforms();
            var view = new DeathCamView(player.transform, "test");
            view.Begin(new Vector3(0f, 1.6f, 0f), 0f);

            // 1.5m 上・2m 後ろへ下げたいが、後ろの壁 (z = -1.5 の面) で止まる。
            view.Frame(null, 1.5f, 2f);

            Assert.That(camera.transform.position.z, Is.GreaterThan(-1.5f));
            Assert.That(camera.transform.position.z, Is.LessThan(0f), "the capsule of the owner does not shorten the boom to nothing");
            view.Restore(true);
        }

        [Test]
        public void ALaterBorrowerTakesTheCameraAndTheEarlierOneIsToldAndPutBack()
        {
            var camera = Player(out var player);
            var first = new DeathCamView(player.transform, "first");
            var second = new DeathCamView(player.transform, "second");
            var preempted = 0;
            first.Preempted += () => preempted++;

            first.Begin(Vector3.zero, 0f);
            first.FrameEye(new Vector3(5f, 5f, 5f), 0f);

            Assert.That(second.TryBegin(Vector3.zero, 0f), Is.False, "the photo mode waits while another view has the camera");

            second.Begin(Vector3.zero, 0f);

            Assert.That(preempted, Is.EqualTo(1));
            Assert.That(first.IsEngaged, Is.False);
            Assert.That(second.IsEngaged, Is.True);
            second.Restore(true);
            Assert.That(Vector3.Distance(camera.transform.localPosition, CameraLocalPosition), Is.LessThan(1e-4f), "back to where the first one found it");
        }

        [Test]
        public void TheStandInReadsTheLookActionAndRejectsAMissingOwner()
        {
            Player(out var player);
            var rig = new StandInCameraRig(player.transform);

            Assert.That(rig.ReadLookDegrees(null, 1f), Is.EqualTo(Vector2.zero));
            Assert.That(rig.MaxPitch, Is.EqualTo(LookAngles.DefaultMaxPitch));
            Assert.That(rig.ShoulderOffset, Is.EqualTo(StandInCameraRig.DefaultShoulderOffset));
            Assert.Throws<ArgumentNullException>(() => new StandInCameraRig(null));
            Assert.Throws<ArgumentNullException>(() => new DeathCamView(null, "test"));
            Assert.Throws<ArgumentNullException>(() => StandInCameraRig.FindChildCamera(null));
        }

        [Test]
        public void APhotoCameraStaysInsideItsRadiusAndRestoresTheLens()
        {
            var camera = Player(out var player);
            camera.fieldOfView = 70f;
            var spec = new PhotoModeSpec(
                2f,
                PhotoModeSpec.DefaultMoveSpeed,
                PhotoModeSpec.DefaultMinFieldOfView,
                PhotoModeSpec.DefaultMaxFieldOfView,
                PhotoModeSpec.DefaultFieldOfViewStep,
                PhotoModeSpec.DefaultMaxRoll,
                PhotoModeSpec.DefaultRollSpeed,
                PhotoModeSpec.DefaultStartHeight,
                PhotoModeSpec.DefaultStartBackDistance);
            var photo = new PhotoModeCamera(player.transform, spec);

            Assert.That(photo.Begin(), Is.True);
            Assert.That(photo.Center, Is.EqualTo(player.transform.TransformPoint(CameraLocalPosition)), "the stand-in takes the camera as the eye");

            photo.Advance(new Vector2(0f, 1f), Vector2.zero, 1, 0f, false, 10f);

            Assert.That(Vector3.Distance(camera.transform.position, photo.Center), Is.LessThanOrEqualTo(2f + 1e-3f));
            Assert.That(camera.fieldOfView, Is.LessThan(70f), "zooming in narrows the lens");

            photo.End();

            Assert.That(camera.fieldOfView, Is.EqualTo(70f));
            Assert.That(DeathCamView.IsBorrowed(camera), Is.False);
        }

        private Camera Player(out GameObject player)
        {
            player = new GameObject("player");
            _objects.Add(player);
            var cameraObject = new GameObject("camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = CameraLocalPosition;
            return cameraObject.AddComponent<Camera>();
        }

        private void Wall(Vector3 center)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "wall";
            wall.transform.position = center;
            _objects.Add(wall);
            Physics.SyncTransforms();
        }

        private sealed class RecordingRig : ICameraBorrowRig
        {
            private readonly ICameraBorrowRig _inner;

            public RecordingRig(ICameraBorrowRig inner)
            {
                _inner = inner;
            }

            public List<string> Calls { get; } = new List<string>();

            public Camera Camera => _inner.Camera;

            public float MaxPitch => _inner.MaxPitch;

            public Vector3 ShoulderOffset => _inner.ShoulderOffset;

            public Vector3 EyePosition => _inner.EyePosition;

            public void Suspend(bool keepFirstPerson)
            {
                Calls.Add("Suspend(" + keepFirstPerson + ")");
            }

            public void Resume(bool reenableView)
            {
                Calls.Add("Resume(" + reenableView + ")");
            }

            public Vector3 ResolveBoomPosition(Vector3 origin, Vector3 offset, Transform ignoreRoot)
            {
                return _inner.ResolveBoomPosition(origin, offset, ignoreRoot);
            }

            public Vector3 ResolveFreeMove(Vector3 from, Vector3 delta)
            {
                return _inner.ResolveFreeMove(from, delta);
            }

            public Vector2 ReadLookDegrees(InputAction action, float deltaSeconds)
            {
                return _inner.ReadLookDegrees(action, deltaSeconds);
            }
        }
    }
}

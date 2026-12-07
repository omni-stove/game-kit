using System.Collections.Generic;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Brawler.Tests
{
    public sealed class BeltCameraTests
    {
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _camera = new GameObject("BrawlerCameraTest").AddComponent<Camera>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_camera.gameObject);
        }

        [Test]
        public void TheCameraLooksAtTheLaneFromAboveAndInFront()
        {
            var view = ViewSpec.Default;

            BeltCamera.Frame(_camera, view, 5f, 3f);

            Assert.That(_camera.orthographic, Is.False);
            Assert.That(_camera.fieldOfView, Is.EqualTo(view.FieldOfView).Within(1e-4f));
            var position = _camera.transform.position;
            Assert.That(position.x, Is.EqualTo(5f));
            Assert.That(position.y, Is.EqualTo(view.CameraHeight).Within(1e-4f));
            Assert.That(position.z, Is.EqualTo(1.5f - view.CameraDistance).Within(1e-4f));
            var forward = _camera.transform.forward;
            Assert.That(forward.x, Is.EqualTo(0f).Within(1e-4f), "the camera looks straight across, not along the road");
            Assert.That(forward.z, Is.GreaterThan(0f), "the camera looks into the lane");
            Assert.That(forward.y, Is.LessThan(0f), "the camera looks down a little");
        }

        [Test]
        public void TheLensTakesTheClipsAndFieldOfViewFromTheView()
        {
            var view = new ViewSpec(fieldOfView: 50f, nearClip: 0.5f, farClip: 80f);
            _camera.orthographic = true;

            BeltCamera.Lens(_camera, view);

            Assert.That(_camera.orthographic, Is.False);
            Assert.That(_camera.fieldOfView, Is.EqualTo(50f).Within(1e-4f));
            Assert.That(_camera.nearClipPlane, Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(_camera.farClipPlane, Is.EqualTo(80f).Within(1e-4f));
            Assert.Throws<System.ArgumentNullException>(() => BeltCamera.Lens(null, view));
            Assert.Throws<System.ArgumentNullException>(() => BeltCamera.Lens(_camera, null));
        }

        [Test]
        public void TheRigFollowsTheLaneMiddleAndStandsOffInFront()
        {
            var view = new ViewSpec(cameraHeight: 4f, cameraDistance: 6f, lookHeight: 1.5f);

            Assert.That(BeltCamera.Focus(7f, view, 3f), Is.EqualTo(new Vector3(7f, 1.5f, 1.5f)));
            Assert.That(BeltCamera.Offset(view), Is.EqualTo(new Vector3(0f, 2.5f, -6f)));
            Assert.Throws<System.ArgumentNullException>(() => BeltCamera.Focus(0f, null, 3f));
            Assert.Throws<System.ArgumentNullException>(() => BeltCamera.Offset(null));
        }

        [Test]
        public void TheCameraStaysInsideALockedSection()
        {
            var game = new Game(Content.Default, StageCatalog.Default.Stages[0].Id, new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false);
            game.Step(InputFrame.None, new List<GameEvent>());
            Assert.That(game.Locked, Is.True);
            var view = ViewSpec.Default;
            var half = view.HalfWidth(16f / 9f);

            var x = BeltCamera.TargetX(game, view, 16f / 9f);

            Assert.That(x - half, Is.GreaterThanOrEqualTo(game.MinX - 1e-4f));
            Assert.That(x + half, Is.LessThanOrEqualTo(game.MaxX + 1e-4f));
        }
    }
}

using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class OverheadCameraTests
    {
        private static readonly MapFrame _frame = new MapFrame(40, 40);

        [Test]
        public void PanningForwardMovesTowardTheTopOfTheMapAtThePanSpeed()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(new Vector2(0f, 1f), 0f, 0f, 0.5f);

            Assert.That(rig.Focus.X, Is.EqualTo(20f).Within(1e-4f));
            Assert.That(rig.Focus.Y, Is.EqualTo(20f - (14f * 0.5f)).Within(1e-4f));
        }

        [Test]
        public void TheConfiguredSpeedsAreRead()
        {
            var rig = new OverheadCamera(new OverheadCameraSpec(panSpeed: 4f, rotateSpeed: 30f, zoomStep: 5f), _frame, new MapPoint(20f, 20f));

            rig.Step(new Vector2(0f, 1f), 0f, 1f, 1f);
            Assert.That(rig.Focus.Y, Is.EqualTo(16f).Within(1e-4f));
            Assert.That(rig.Distance, Is.EqualTo(13f));

            rig.Step(Vector2.zero, 1f, 0f, 2f);
            Assert.That(rig.Yaw, Is.EqualTo(60f).Within(1e-3f));
        }

        [Test]
        public void ALongPanIsCutToTheLengthOfOne()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(new Vector2(0f, 3f), 0f, 0f, 0.5f);

            Assert.That(rig.Focus.Y, Is.EqualTo(13f).Within(1e-4f));
        }

        [Test]
        public void RotatingTurnsWhichWayForwardPans()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(Vector2.zero, 1f, 0f, 1f);
            Assert.That(rig.Yaw, Is.EqualTo(90f).Within(1e-3f));

            rig.Step(new Vector2(0f, 1f), 0f, 0f, 0.5f);
            Assert.That(rig.Focus.X, Is.EqualTo(27f).Within(1e-3f));
            Assert.That(rig.Focus.Y, Is.EqualTo(20f).Within(1e-3f));
        }

        [Test]
        public void TheYawWrapsAroundAFullTurn()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(Vector2.zero, -1f, 0f, 1f);

            Assert.That(rig.Yaw, Is.EqualTo(270f).Within(1e-3f));
        }

        [Test]
        public void ZoomStaysBetweenTheLimits()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(20f, 20f));
            Assert.That(rig.Distance, Is.EqualTo(18f));

            rig.Step(Vector2.zero, 0f, 1f, 0f);
            Assert.That(rig.Distance, Is.EqualTo(16f));

            rig.Step(Vector2.zero, 0f, 100f, 0f);
            Assert.That(rig.Distance, Is.EqualTo(8f));

            rig.Step(Vector2.zero, 0f, -100f, 0f);
            Assert.That(rig.Distance, Is.EqualTo(36f));
        }

        [Test]
        public void NonFiniteRotateAndZoomAreIgnored()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(Vector2.zero, float.NaN, float.PositiveInfinity, 1f);

            Assert.That(rig.Yaw, Is.EqualTo(0f));
            Assert.That(rig.Distance, Is.EqualTo(18f));
        }

        [Test]
        public void TheFocusStaysWithinTheMapAndItsMargin()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(1f, 1f));

            rig.Step(new Vector2(-1f, 1f), 0f, 0f, 10f);

            Assert.That(rig.Focus.X, Is.EqualTo(-2f));
            Assert.That(rig.Focus.Y, Is.EqualTo(-2f));

            rig.LookAt(new MapPoint(500f, 500f));
            Assert.That(rig.Focus, Is.EqualTo(new MapPoint(42f, 42f)));
        }

        [Test]
        public void TheStartFocusIsKeptWithinTheMargin()
        {
            var rig = new OverheadCamera(new OverheadCameraSpec(boundsMargin: 0f), _frame, new MapPoint(-5f, 50f));

            Assert.That(rig.Focus, Is.EqualTo(new MapPoint(0f, 40f)));
        }

        [TestCase(2f, 300f, -1f, 0f)]
        [TestCase(798f, 300f, 1f, 0f)]
        [TestCase(400f, 595f, 0f, 1f)]
        [TestCase(5f, 5f, -1f, -1f)]
        [TestCase(400f, 300f, 0f, 0f)]
        public void TheScreenEdgePansTowardIt(float x, float y, float expectedX, float expectedY)
        {
            Assert.That(OverheadCamera.EdgePan(new Vector2(x, y), new Vector2(800f, 600f), 8f), Is.EqualTo(new Vector2(expectedX, expectedY)));
        }

        [Test]
        public void NoEdgeMeansNoEdgePan()
        {
            Assert.That(OverheadCamera.EdgePan(new Vector2(0f, 0f), new Vector2(800f, 600f), 0f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void TheEdgePanReadsTheConfiguredEdge()
        {
            var wide = new OverheadCamera(new OverheadCameraSpec(edgePanPixels: 50f), _frame, new MapPoint(20f, 20f));
            var off = new OverheadCamera(new OverheadCameraSpec(edgePanPixels: 0f), _frame, new MapPoint(20f, 20f));

            Assert.That(wide.EdgePan(new Vector2(40f, 300f), new Vector2(800f, 600f)), Is.EqualTo(new Vector2(-1f, 0f)));
            Assert.That(OverheadCamera.EdgePan(new Vector2(40f, 300f), new Vector2(800f, 600f), OverheadCameraSpec.DefaultEdgePanPixels), Is.EqualTo(Vector2.zero));
            Assert.That(off.EdgePan(new Vector2(0f, 0f), new Vector2(800f, 600f)), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void ApplyPutsTheCameraAboveAndBehindTheFocusLookingAtIt()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(10f, 30f));
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                rig.Apply(camera);

                var target = _frame.ToWorld(rig.Focus);
                var pitch = 55f * Mathf.Deg2Rad;
                Assert.That(camera.transform.position.y, Is.EqualTo(Mathf.Sin(pitch) * rig.Distance).Within(1e-3f));
                Assert.That(camera.transform.position.z, Is.LessThan(target.z));
                Assert.That(Vector3.Angle(camera.transform.forward, target - camera.transform.position), Is.LessThan(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void LookingStraightDownKeepsTheScreenTopAlongTheRotatedForward()
        {
            var rig = new OverheadCamera(new OverheadCameraSpec(pitch: 90f), _frame, new MapPoint(10f, 30f));
            rig.Step(Vector2.zero, 1f, 0f, 1f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                rig.Apply(camera);

                var target = _frame.ToWorld(rig.Focus);
                var yaw = rig.Yaw * Mathf.Deg2Rad;
                var forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                Assert.That(camera.transform.position.x, Is.EqualTo(target.x).Within(1e-3f));
                Assert.That(camera.transform.position.z, Is.EqualTo(target.z).Within(1e-3f));
                Assert.That(camera.transform.position.y, Is.EqualTo(rig.Distance).Within(1e-3f));
                Assert.That(Vector3.Angle(camera.transform.forward, Vector3.down), Is.LessThan(0.01f));
                Assert.That(Vector3.Angle(camera.transform.up, forward), Is.LessThan(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void ANegativeTimeIsRefused()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(1f, 1f));

            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Step(Vector2.zero, 0f, 0f, -1f));
            Assert.Throws<ArgumentNullException>(() => rig.Apply(null));
            Assert.Throws<ArgumentNullException>(() => new OverheadCamera(null, _frame, MapPoint.Zero));
        }

        [Test]
        public void MapPointsAndWorldPointsRoundTrip()
        {
            var frame = new MapFrame(16, 8);

            Assert.That(frame.ToWorld(new MapPoint(3f, 1f)), Is.EqualTo(new Vector3(3f, 0f, 7f)));
            Assert.That(frame.ToWorld(new MapPoint(3f, 1f), 2f), Is.EqualTo(new Vector3(3f, 2f, 7f)));
            Assert.That(frame.ToMap(new Vector3(3f, 0f, 7f)), Is.EqualTo(new MapPoint(3f, 1f)));
        }

        [Test]
        public void AFrameNeedsAtLeastOneCell()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MapFrame(0, 8));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MapFrame(8, 0));
        }

        [Test]
        public void AScreenRayDownTheMiddleHitsTheFocus()
        {
            var rig = new OverheadCamera(OverheadCameraSpec.Default, _frame, new MapPoint(10f, 30f));
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                rig.Apply(camera);

                Assert.That(_frame.TryPointAt(camera, Middle(camera), out var point), Is.True);
                Assert.That(point.X, Is.EqualTo(10f).Within(1e-2f));
                Assert.That(point.Y, Is.EqualTo(30f).Within(1e-2f));
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void AScreenRayThatMissesTheGroundPointsAtNothing()
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                camera.transform.SetPositionAndRotation(new Vector3(0f, 10f, 0f), Quaternion.Euler(-30f, 0f, 0f));

                Assert.That(_frame.TryPointAt(camera, Middle(camera), out var point), Is.False);
                Assert.That(point, Is.EqualTo(default(MapPoint)));
                Assert.Throws<ArgumentNullException>(() => _frame.TryPointAt(null, Vector2.zero, out _));
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        // 画面の大きさはテストを回す環境で変わるので、カメラの画素の数から真ん中を出す。
        private static Vector2 Middle(Camera camera)
        {
            return new Vector2(camera.pixelWidth * 0.5f, camera.pixelHeight * 0.5f);
        }
    }
}

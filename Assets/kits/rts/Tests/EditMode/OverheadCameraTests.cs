using System;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace Rts.Tests
{
    public sealed class OverheadCameraTests
    {
        private static readonly MapFrame _frame = new MapFrame(40, 40);

        [Test]
        public void PanningForwardMovesTowardTheTopOfTheMapAtThePanSpeed()
        {
            var rig = new OverheadCamera(ViewSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(new Vector2(0f, 1f), 0f, 0f, 0.5f);

            Assert.That(rig.Focus.X, Is.EqualTo(20f).Within(1e-4f));
            Assert.That(rig.Focus.Y, Is.EqualTo(20f - (ViewSpec.DefaultPanSpeed * 0.5f)).Within(1e-4f));
        }

        [Test]
        public void RotatingTurnsWhichWayForwardPans()
        {
            var rig = new OverheadCamera(ViewSpec.Default, _frame, new MapPoint(20f, 20f));

            rig.Step(Vector2.zero, 1f, 0f, 1f);
            Assert.That(rig.Yaw, Is.EqualTo(ViewSpec.DefaultRotateSpeed).Within(1e-3f));

            rig.Step(new Vector2(0f, 1f), 0f, 0f, 0.5f);
            Assert.That(rig.Focus.X, Is.EqualTo(20f + (ViewSpec.DefaultPanSpeed * 0.5f)).Within(1e-3f));
            Assert.That(rig.Focus.Y, Is.EqualTo(20f).Within(1e-3f));
        }

        [Test]
        public void ZoomStaysBetweenTheLimits()
        {
            var rig = new OverheadCamera(ViewSpec.Default, _frame, new MapPoint(20f, 20f));
            Assert.That(rig.Distance, Is.EqualTo(ViewSpec.DefaultStartDistance));

            rig.Step(Vector2.zero, 0f, 1f, 0f);
            Assert.That(rig.Distance, Is.EqualTo(ViewSpec.DefaultStartDistance - ViewSpec.DefaultZoomStep));

            rig.Step(Vector2.zero, 0f, 100f, 0f);
            Assert.That(rig.Distance, Is.EqualTo(ViewSpec.DefaultMinDistance));

            rig.Step(Vector2.zero, 0f, -100f, 0f);
            Assert.That(rig.Distance, Is.EqualTo(ViewSpec.DefaultMaxDistance));
        }

        [Test]
        public void TheFocusStaysWithinTheMapAndItsMargin()
        {
            var rig = new OverheadCamera(ViewSpec.Default, _frame, new MapPoint(1f, 1f));

            rig.Step(new Vector2(-1f, 1f), 0f, 0f, 10f);

            Assert.That(rig.Focus.X, Is.EqualTo(-ViewSpec.DefaultBoundsMargin));
            Assert.That(rig.Focus.Y, Is.EqualTo(-ViewSpec.DefaultBoundsMargin));

            rig.LookAt(new MapPoint(500f, 500f));
            Assert.That(rig.Focus, Is.EqualTo(new MapPoint(40f + ViewSpec.DefaultBoundsMargin, 40f + ViewSpec.DefaultBoundsMargin)));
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
        public void ApplyPutsTheCameraAboveAndBehindTheFocusLookingAtIt()
        {
            var rig = new OverheadCamera(ViewSpec.Default, _frame, new MapPoint(10f, 30f));
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                rig.Apply(camera);

                var target = _frame.ToWorld(rig.Focus);
                var pitch = ViewSpec.DefaultPitch * Mathf.Deg2Rad;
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
            var rig = new OverheadCamera(new ViewSpec(pitch: 90f), _frame, new MapPoint(10f, 30f));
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
            var rig = new OverheadCamera(ViewSpec.Default, _frame, new MapPoint(1f, 1f));

            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Step(Vector2.zero, 0f, 0f, -1f));
        }

        [Test]
        public void MapPointsAndWorldPointsRoundTrip()
        {
            var frame = new MapFrame(16, 8);

            Assert.That(frame.ToWorld(new MapPoint(3f, 1f)), Is.EqualTo(new Vector3(3f, 0f, 7f)));
            Assert.That(frame.ToMap(new Vector3(3f, 0f, 7f)), Is.EqualTo(new MapPoint(3f, 1f)));
        }
    }
}

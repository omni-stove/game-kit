using System;
using NUnit.Framework;
using Platformer.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Platformer.Tests
{
    public sealed class SideCameraTests
    {
        private static readonly Vector2 View = new Vector2(16f, 12f);

        [Test]
        public void ARoomSmallerThanTheViewIsCenteredWhereverThePlayerIs()
        {
            Assert.That(SideCamera.Center(new Vector2(1f, 1f), new Vector2(10f, 8f), View), Is.EqualTo(new Vector2(5f, 4f)));
            Assert.That(SideCamera.Center(new Vector2(9f, 7f), new Vector2(10f, 8f), View), Is.EqualTo(new Vector2(5f, 4f)));
        }

        [Test]
        public void AWideRoomFollowsThePlayerAndStopsAtItsEnds()
        {
            var room = new Vector2(30f, 10f);

            Assert.That(SideCamera.Center(new Vector2(15f, 2f), room, View), Is.EqualTo(new Vector2(15f, 5f)));
            Assert.That(SideCamera.Center(new Vector2(2f, 2f), room, View), Is.EqualTo(new Vector2(8f, 5f)), "the left end");
            Assert.That(SideCamera.Center(new Vector2(29f, 2f), room, View), Is.EqualTo(new Vector2(22f, 5f)), "the right end");
        }

        [Test]
        public void ATallRoomFollowsThePlayerUpAndDown()
        {
            var room = new Vector2(4f, 20f);

            Assert.That(SideCamera.Center(new Vector2(2f, 1f), room, View), Is.EqualTo(new Vector2(2f, 6f)), "the bottom");
            Assert.That(SideCamera.Center(new Vector2(2f, 10f), room, View), Is.EqualTo(new Vector2(2f, 10f)));
            Assert.That(SideCamera.Center(new Vector2(2f, 19f), room, View), Is.EqualTo(new Vector2(2f, 14f)), "the top");
        }

        [Test]
        public void FramingLooksFromTheSideWithAnOrthographicCamera()
        {
            var camera = new GameObject("PlatformerCameraTest").AddComponent<Camera>();
            try
            {
                camera.aspect = 2f;

                SideCamera.Frame(camera, new Vector2(2f, 1f), new Vector2(40f, 10f), 10f, 7f);

                Assert.That(camera.orthographic, Is.True);
                Assert.That(camera.orthographicSize, Is.EqualTo(5f));
                Assert.That(camera.nearClipPlane, Is.EqualTo(SideCamera.NearClip));
                Assert.That(camera.farClipPlane, Is.EqualTo(14f), "as deep behind the room as in front of it");
                Assert.That(camera.transform.position, Is.EqualTo(new Vector3(10f, 5f, -7f)));
                Assert.That(camera.transform.rotation, Is.EqualTo(Quaternion.identity));
                Assert.Throws<ArgumentOutOfRangeException>(() => SideCamera.Frame(camera, Vector2.zero, Vector2.one, 0f, 1f));
                Assert.Throws<ArgumentOutOfRangeException>(() => SideCamera.Frame(camera, Vector2.zero, Vector2.one, 1f, 0f));
                Assert.Throws<ArgumentNullException>(() => SideCamera.Frame(null, Vector2.zero, Vector2.one, 1f, 1f));
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void TheRigFollowsAPointOnTheRoomAndStaysTheDistanceInFront()
        {
            Assert.That(SideCamera.Focus(new Vector2(2f, 1f), new Vector2(40f, 10f), 10f, 2f), Is.EqualTo(new Vector3(10f, 5f, 0f)));
            Assert.That(SideCamera.Focus(new Vector2(30f, 1f), new Vector2(40f, 10f), 10f, 2f), Is.EqualTo(new Vector3(30f, 5f, 0f)));
            Assert.That(SideCamera.Focus(new Vector2(2f, 1f), new Vector2(40f, 10f), 10f, 0f), Is.EqualTo(new Vector3(5f, 5f, 0f)), "no aspect is taken as square");
            Assert.That(SideCamera.Offset(12f), Is.EqualTo(new Vector3(0f, 0f, -12f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => SideCamera.Offset(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => SideCamera.Focus(Vector2.zero, Vector2.one, float.PositiveInfinity, 1f));
        }
    }
}

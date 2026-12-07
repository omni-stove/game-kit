using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class PairFramingTests
    {
        private const float Fov = 60f;
        private const float Aspect = 16f / 9f;
        private const float Height = 2f;
        private const float Margin = 0.8f;

        private static float TanY => Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Margin;

        private static float TanX => TanY * Aspect;

        [Test]
        public void WhenBothFitTheCameraSitsAtTheGivenDistanceAndHeightBehindTheOwnBody()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(Vector3.Distance(pose.position, new Vector3(0f, 3f, -19f)), Is.LessThan(1e-4f), "behind the own body, away from the other");
            var focus = (own + other + (Vector3.up * Height)) * 0.5f;
            Assert.That(Vector3.Angle(pose.rotation * Vector3.forward, focus - pose.position), Is.LessThan(0.01f), "looks at the middle of the two");
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void ItPullsBackKeepingTheAngleWhenTheOtherBodyWouldLeaveTheView()
        {
            var own = Vector3.zero;
            var other = new Vector3(1f, 30f, 0.5f);

            var pose = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, Aspect);

            var back = new Vector3(pose.position.x, 0f, pose.position.z);
            Assert.That(back.magnitude, Is.GreaterThan(7f), "pulled further than the given distance");
            Assert.That(pose.position.y / back.magnitude, Is.EqualTo(3f / 7f).Within(1e-4f), "the height grows with the distance");
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void TheCameraTurnsAroundWithTheBodies()
        {
            var own = new Vector3(5f, 0f, 0f);
            var other = new Vector3(-5f, 0f, 0f);

            var pose = PairFraming.Frame(own, Vector3.left, other, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(pose.position.x, Is.EqualTo(12f).Within(1e-4f));
            Assert.That(pose.position.z, Is.EqualTo(0f).Within(1e-4f));
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void BodiesOnTheSameSpotFallBackToBehindTheFacing()
        {
            var at = new Vector3(2f, 0f, 2f);

            var pose = PairFraming.Frame(at, Vector3.right, at, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(pose.position.x, Is.LessThan(at.x), "behind a body facing +x");
            Assert.That(pose.position.z, Is.EqualTo(at.z).Within(1e-4f));

            var noFacing = PairFraming.Frame(at, Vector3.zero, at, Height, 7f, 3f, Margin, Fov, Aspect);
            Assert.That(noFacing.position.z, Is.LessThan(at.z), "with no facing either, the camera goes to -z");
        }

        [Test]
        public void TheCameraStaysInsideTheArea()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, Aspect, 10f, 15f);

            Assert.That(pose.position.z, Is.EqualTo(-15f).Within(1e-4f), "held at the back wall rather than behind it");
            Assert.That(Mathf.Abs(pose.position.x), Is.LessThanOrEqualTo(10f));
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void AnUnknownAspectFallsBackToTheDefault()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var expected = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, PairFraming.DefaultAspect);

            Assert.That(PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, 0f).position, Is.EqualTo(expected.position));
            Assert.That(PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, float.NaN).position, Is.EqualTo(expected.position));
            Assert.That(PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, float.PositiveInfinity).position, Is.EqualTo(expected.position));
            Assert.That(PairFraming.DefaultAspect, Is.EqualTo(16f / 9f));
        }

        [Test]
        public void ATighterMarginPullsTheCameraFurtherBack()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var loose = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, 1f, Fov, Aspect);
            var tight = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, 0.3f, Fov, Aspect);

            Assert.That(Vector3.Distance(tight.position, own), Is.GreaterThan(Vector3.Distance(loose.position, own)));
        }

        [Test]
        public void RefusesSettingsItCannotFrameWith()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 0f, 3f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, float.PositiveInfinity, 3f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, -1f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, Margin, 0f, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, Margin, 180f, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, Margin, float.NaN, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, 0f, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, 1.01f, Fov, Aspect));
            Assert.DoesNotThrow(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 0f, 1f, Fov, Aspect));
            Assert.Throws<ArgumentNullException>(() => PairFraming.Apply(null, new Pose(Vector3.zero, Quaternion.identity)));
        }

        [Test]
        public void ApplyPutsTheCameraAtThePose()
        {
            var camera = new GameObject("PairFramingTest").AddComponent<Camera>();
            try
            {
                var pose = new Pose(new Vector3(1f, 2f, 3f), Quaternion.Euler(10f, 20f, 0f));

                PairFraming.Apply(camera, pose);

                Assert.That(Vector3.Distance(camera.transform.position, pose.position), Is.LessThan(1e-4f));
                Assert.That(Quaternion.Angle(camera.transform.rotation, pose.rotation), Is.LessThan(0.01f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void APointBehindOrOutsideTheAnglesIsNotSeen()
        {
            var pose = new Pose(Vector3.zero, Quaternion.identity);

            Assert.That(PairFraming.Sees(pose, new Vector3(0f, 0f, 5f), 1f, 1f), Is.True);
            Assert.That(PairFraming.Sees(pose, new Vector3(5f, 0f, 5f), 1f, 1f), Is.True, "on the edge counts as seen");
            Assert.That(PairFraming.Sees(pose, new Vector3(5.1f, 0f, 5f), 1f, 1f), Is.False);
            Assert.That(PairFraming.Sees(pose, new Vector3(0f, 6f, 5f), 1f, 1f), Is.False);
            Assert.That(PairFraming.Sees(pose, new Vector3(0f, 0f, -5f), 1f, 1f), Is.False, "behind the camera");
        }

        private static void AssertSeesBoth(Pose pose, Vector3 own, Vector3 other)
        {
            var up = Vector3.up * Height;
            Assert.That(PairFraming.Sees(pose, own, TanX, TanY), Is.True, "the own body's feet");
            Assert.That(PairFraming.Sees(pose, own + up, TanX, TanY), Is.True, "the own body's head");
            Assert.That(PairFraming.Sees(pose, other, TanX, TanY), Is.True, "the other body's feet");
            Assert.That(PairFraming.Sees(pose, other + up, TanX, TanY), Is.True, "the other body's head");
        }
    }
}

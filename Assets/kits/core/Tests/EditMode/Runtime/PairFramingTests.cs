using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    // 引き方の計算そのものは core の CameraFramingModelTests が確かめる。ここでは引数を spec に渡し、Unity の Pose に戻すことを確かめる。
    public sealed class PairFramingTests
    {
        private const float Fov = 60f;
        private const float Aspect = 16f / 9f;
        private const float Height = 2f;
        private const float Margin = 0.8f;

        [Test]
        public void ItFramesTheSameWayAsTheCoreModelWithTheGivenValues()
        {
            var own = new Vector3(0f, 0f, -4f);
            var other = new Vector3(15f, 1f, 9f);
            var model = new CameraFramingModel(new CameraFramingSpec(5f, 2.5f, 0.6f, targetHeight: 1.5f));

            var pose = PairFraming.Frame(own, Vector3.forward, other, 1.5f, 5f, 2.5f, 0.6f, Fov, Aspect, 12f, 9f);
            var expected = model.Frame(own.ToNumerics(), System.Numerics.Vector3.UnitZ, new[] { other.ToNumerics() }, Fov, Aspect, 12f, 9f);

            Assert.That(Vector3.Distance(pose.position, expected.Position.ToUnity()), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(pose.rotation, expected.Rotation.ToUnity()), Is.LessThan(0.01f));
        }

        [Test]
        public void WhenBothFitTheCameraSitsAtTheGivenDistanceAndHeightBehindTheOwnBody()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(Vector3.Distance(pose.position, new Vector3(0f, 3f, -19f)), Is.LessThan(1e-4f), "behind the own body, away from the other");
            var focus = (own + other + (Vector3.up * Height)) * 0.5f;
            Assert.That(Vector3.Angle(pose.rotation * Vector3.forward, focus - pose.position), Is.LessThan(0.01f), "looks at the middle of the two");
        }

        [Test]
        public void ADifferentTuningIsFramedWithThatTuning()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var loose = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, 1f, Fov, Aspect);
            var tight = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, 0.3f, Fov, Aspect);
            var looseAgain = PairFraming.Frame(own, Vector3.forward, other, Height, 7f, 3f, 1f, Fov, Aspect);

            Assert.That(Vector3.Distance(tight.position, own), Is.GreaterThan(Vector3.Distance(loose.position, own)));
            Assert.That(looseAgain.position, Is.EqualTo(loose.position));
            Assert.That(PairFraming.DefaultAspect, Is.EqualTo(CameraFramingModel.DefaultAspect));
            Assert.That(PairFraming.PullStep, Is.EqualTo(CameraFramingSpec.DefaultPullStep));
            Assert.That(PairFraming.MaxPullSteps, Is.EqualTo(CameraFramingSpec.DefaultMaxPullSteps));
        }

        [Test]
        public void RefusesSettingsItCannotFrameWith()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 0f, 3f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, float.PositiveInfinity, 3f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, -1f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => PairFraming.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, Margin, 0f, Aspect));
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
        public void SeesReadsTheUnityPose()
        {
            var pose = new Pose(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));

            Assert.That(PairFraming.Sees(pose, new Vector3(5f, 0f, 0f), 1f, 1f), Is.True, "in front of a camera turned to +x");
            Assert.That(PairFraming.Sees(pose, new Vector3(0f, 0f, 5f), 1f, 1f), Is.False);
            Assert.That(PairFraming.Sees(pose, new Vector3(-5f, 0f, 0f), 1f, 1f), Is.False, "behind the camera");
        }
    }
}

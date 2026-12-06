using System;
using Arena.Core;
using NUnit.Framework;
using UnityEngine;
using CameraRig = Arena.Runtime.CameraRig;

namespace Arena.Tests
{
    public sealed class CameraRigTests
    {
        private const float Fov = 60f;
        private const float Aspect = 16f / 9f;
        private const float Height = 2f;
        private const float Margin = 0.8f;

        private static float TanY => Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Margin;

        private static float TanX => TanY * Aspect;

        [Test]
        public void WhenBothFitTheCameraSitsAtTheTunedDistanceAndHeightBehindTheOwnRobot()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = CameraRig.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(Vector3.Distance(pose.position, new Vector3(0f, 3f, -19f)), Is.LessThan(1e-4f), "behind the own robot, away from the other");
            var focus = (own + other + (Vector3.up * Height)) * 0.5f;
            Assert.That(Vector3.Angle(pose.rotation * Vector3.forward, focus - pose.position), Is.LessThan(0.01f), "looks at the middle of the two");
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void ItPullsBackKeepingTheAngleWhenTheOtherRobotWouldLeaveTheView()
        {
            var own = Vector3.zero;
            var other = new Vector3(1f, 30f, 0.5f);

            var pose = CameraRig.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, Aspect);

            var back = new Vector3(pose.position.x, 0f, pose.position.z);
            Assert.That(back.magnitude, Is.GreaterThan(7f), "pulled further than the tuned distance");
            Assert.That(pose.position.y / back.magnitude, Is.EqualTo(3f / 7f).Within(1e-4f), "the height grows with the distance");
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void TheCameraTurnsAroundWithTheRobots()
        {
            var own = new Vector3(5f, 0f, 0f);
            var other = new Vector3(-5f, 0f, 0f);

            var pose = CameraRig.Frame(own, Vector3.left, other, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(pose.position.x, Is.EqualTo(12f).Within(1e-4f));
            Assert.That(pose.position.z, Is.EqualTo(0f).Within(1e-4f));
            AssertSeesBoth(pose, own, other);
        }

        [Test]
        public void RobotsOnTheSameSpotFallBackToBehindTheFacing()
        {
            var at = new Vector3(2f, 0f, 2f);

            var pose = CameraRig.Frame(at, Vector3.right, at, Height, 7f, 3f, Margin, Fov, Aspect);

            Assert.That(pose.position.x, Is.LessThan(at.x), "behind a robot facing +x");
            Assert.That(pose.position.z, Is.EqualTo(at.z).Within(1e-4f));

            var noFacing = CameraRig.Frame(at, Vector3.zero, at, Height, 7f, 3f, Margin, Fov, Aspect);
            Assert.That(noFacing.position.z, Is.LessThan(at.z), "with no facing either, the camera goes to -z");
        }

        [Test]
        public void AnUnknownAspectFallsBackToTheDefault()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var pose = CameraRig.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, 0f);
            var expected = CameraRig.Frame(own, Vector3.forward, other, Height, 7f, 3f, Margin, Fov, CameraRig.DefaultAspect);

            Assert.That(pose.position, Is.EqualTo(expected.position));
        }

        [Test]
        public void RefusesSettingsItCannotFrameWith()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 0f, 3f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, -1f, Margin, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, Margin, 0f, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, Margin, float.NaN, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, 0f, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, 1.01f, Fov, Aspect));
            Assert.DoesNotThrow(() => CameraRig.Frame(Vector3.zero, Vector3.forward, Vector3.one, Height, 7f, 3f, 1f, Fov, Aspect));
            Assert.Throws<ArgumentNullException>(() => CameraRig.Frame(null, Game.FirstId, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(LookTests.Duel(StageSpec.OpenId), 7, Fov, Aspect));
            Assert.Throws<ArgumentNullException>(() => CameraRig.Follow(null, LookTests.Duel(StageSpec.OpenId), Game.FirstId));
        }

        [Test]
        public void AGameIsFramedWithItsTuningFromTheGivenRobot()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            var spec = game.Content.Spec;

            var first = CameraRig.Frame(game, Game.FirstId, Fov, Aspect);
            var second = CameraRig.Frame(game, Game.SecondId, Fov, Aspect);

            var own = new Vector3(game.First.Position.X, game.First.Position.Y, game.First.Position.Z);
            var other = new Vector3(game.Second.Position.X, game.Second.Position.Y, game.Second.Position.Z);
            Assert.That(Vector3.Distance(own, first.position), Is.LessThan(Vector3.Distance(other, first.position)), "behind the first robot");
            Assert.That(Vector3.Distance(other, second.position), Is.LessThan(Vector3.Distance(own, second.position)), "behind the second robot");
            Assert.That(first.position.y - own.y, Is.EqualTo(spec.CameraHeight).Within(1e-3f));
            AssertSeesBoth(first, own, other);
        }

        [Test]
        public void AGameIsFramedWithTheFitMarginInItsTuning()
        {
            var content = Content.Default;
            var tight = new Content(new Spec(cameraFitMargin: 0.3f), content.Parts, content.Robots, content.Stages, content.Behaviors);
            var game = new Game(tight, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);
            var own = Arena.Runtime.ArenaStage.ToUnity(game.First.Position);
            var other = Arena.Runtime.ArenaStage.ToUnity(game.Second.Position);
            var facing = Arena.Runtime.ArenaStage.ToUnity(game.First.Facing);

            var pose = CameraRig.Frame(game, Game.FirstId, Fov, Aspect);
            var expected = CameraRig.Frame(own, facing, other, tight.Spec.RobotHeight, tight.Spec.CameraDistance, tight.Spec.CameraHeight, 0.3f, Fov, Aspect,
                game.Stage.Spec.Width * 0.5f, game.Stage.Spec.Depth * 0.5f);

            Assert.That(Vector3.Distance(pose.position, expected.position), Is.LessThan(1e-4f));
        }

        [Test]
        public void ATighterMarginPullsTheCameraFurtherBack()
        {
            var own = new Vector3(0f, 0f, -12f);
            var other = new Vector3(0f, 0f, 12f);

            var loose = CameraRig.Frame(own, Vector3.forward, other, Height, 7f, 3f, 1f, Fov, Aspect);
            var tight = CameraRig.Frame(own, Vector3.forward, other, Height, 7f, 3f, 0.3f, Fov, Aspect);

            Assert.That(Vector3.Distance(tight.position, own), Is.GreaterThan(Vector3.Distance(loose.position, own)));
        }

        [Test]
        public void FollowPutsTheCameraWhereFrameSays()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            var camera = new GameObject("CameraRigTest").AddComponent<Camera>();
            try
            {
                CameraRig.Follow(camera, game, Game.FirstId);

                var pose = CameraRig.Frame(game, Game.FirstId, camera.fieldOfView, camera.aspect);
                Assert.That(Vector3.Distance(camera.transform.position, pose.position), Is.LessThan(1e-4f));
                Assert.That(Quaternion.Angle(camera.transform.rotation, pose.rotation), Is.LessThan(0.01f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }

        private static void AssertSeesBoth(Pose pose, Vector3 own, Vector3 other)
        {
            var up = Vector3.up * Height;
            Assert.That(CameraRig.Sees(pose, own, TanX, TanY), Is.True, "the own robot's feet");
            Assert.That(CameraRig.Sees(pose, own + up, TanX, TanY), Is.True, "the own robot's head");
            Assert.That(CameraRig.Sees(pose, other, TanX, TanY), Is.True, "the other robot's feet");
            Assert.That(CameraRig.Sees(pose, other + up, TanX, TanY), Is.True, "the other robot's head");
        }
    }
}

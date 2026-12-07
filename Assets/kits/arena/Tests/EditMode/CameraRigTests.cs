using System;
using Arena.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using CameraRig = Arena.Runtime.CameraRig;

namespace Arena.Tests
{
    // 2 機を収める枠取りそのものは core の CameraFramingModelTests が確かめる。ここでは Game と tuning からの引き方を確かめる。
    public sealed class CameraRigTests
    {
        private const float Fov = 60f;
        private const float Aspect = 16f / 9f;

        [Test]
        public void RefusesWhatItCannotFrame()
        {
            Assert.Throws<ArgumentNullException>(() => CameraRig.Frame(null, Game.FirstId, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraRig.Frame(LookTests.Duel(StageSpec.OpenId), 7, Fov, Aspect));
            Assert.Throws<ArgumentNullException>(() => CameraRig.Follow(null, LookTests.Duel(StageSpec.OpenId), Game.FirstId));
            Assert.That(CameraRig.DefaultAspect, Is.EqualTo(PairFraming.DefaultAspect));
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

            var tanY = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * spec.CameraFitMargin;
            var up = Vector3.up * spec.RobotHeight;
            Assert.That(PairFraming.Sees(first, own, tanY * Aspect, tanY), Is.True, "the own robot's feet");
            Assert.That(PairFraming.Sees(first, other + up, tanY * Aspect, tanY), Is.True, "the other robot's head");
        }

        [Test]
        public void AGameIsFramedWithTheFitMarginInItsTuning()
        {
            var content = Content.Default;
            var tight = new Content(new Spec(cameraFitMargin: 0.3f), content.Parts, content.Robots, content.Stages, content.Behaviors);
            var game = new Game(tight, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);
            var own = game.First.Position.ToUnity();
            var other = game.Second.Position.ToUnity();
            var facing = game.First.Facing.ToUnity();

            var pose = CameraRig.Frame(game, Game.FirstId, Fov, Aspect);
            var expected = PairFraming.Frame(own, facing, other, tight.Spec.RobotHeight, tight.Spec.CameraDistance, tight.Spec.CameraHeight, 0.3f, Fov, Aspect,
                game.Stage.Spec.Width * 0.5f, game.Stage.Spec.Depth * 0.5f);

            Assert.That(Vector3.Distance(pose.position, expected.position), Is.LessThan(1e-4f));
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
    }
}

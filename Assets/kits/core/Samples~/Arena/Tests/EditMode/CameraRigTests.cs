using System;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using CameraRig = GameKit.Runtime.CameraRig;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Arena.Tests
{
    // 自分と対象を収める引きそのものは core の CameraFramingModelTests と CameraRigTests が確かめる。ここでは試合と tuning から core の CameraRig へ渡すものを確かめる。
    public sealed class CameraRigTests
    {
        private const float Fov = 60f;
        private const float Aspect = 16f / 9f;

        [Test]
        public void RefusesWhatItCannotFrame()
        {
            var game = LookTests.Duel(StageSpec.OpenId);

            Assert.Throws<ArgumentNullException>(() => MatchFraming.Frame(null, DuelSeats.FirstId, Fov, Aspect));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchFraming.Frame(game, 7, Fov, Aspect));
            Assert.Throws<ArgumentNullException>(() => MatchFraming.SpecOf(null));
            Assert.Throws<ArgumentNullException>(() => MatchFraming.TryGetSubjects(null, null, DuelSeats.FirstId, out _, out _, out _));
            Assert.Throws<ArgumentNullException>(() => MatchFraming.Follow(null, game, () => null, () => DuelSeats.FirstId));
            Assert.That(MatchFraming.DefaultAspect, Is.EqualTo(CameraFramingModel.DefaultAspect));
        }

        [Test]
        public void TheFramingIsMadeFromTheTuning()
        {
            var tuning = new Spec(cameraDistance: 11f, cameraHeight: 5f, cameraFitMargin: 0.3f);

            var spec = MatchFraming.SpecOf(tuning);

            Assert.That(spec.Distance, Is.EqualTo(11f));
            Assert.That(spec.Height, Is.EqualTo(5f));
            Assert.That(spec.FitMargin, Is.EqualTo(0.3f));
            Assert.That(spec.TargetHeight, Is.EqualTo(tuning.RobotHeight), "the heads of the robots are kept in view");
        }

        [Test]
        public void AGameIsFramedWithItsTuningFromTheGivenRobot()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            var spec = game.Content.Spec;

            var first = MatchFraming.Frame(game, DuelSeats.FirstId, Fov, Aspect);
            var second = MatchFraming.Frame(game, DuelSeats.SecondId, Fov, Aspect);

            var own = game.First().Position.ToUnity();
            var other = game.Second().Position.ToUnity();
            Assert.That(Vector3.Distance(own, first.position), Is.LessThan(Vector3.Distance(other, first.position)), "behind the first robot");
            Assert.That(Vector3.Distance(other, second.position), Is.LessThan(Vector3.Distance(own, second.position)), "behind the second robot");
            Assert.That(first.position.y - own.y, Is.EqualTo(spec.CameraHeight).Within(1e-3f));

            var model = new CameraFramingModel(MatchFraming.SpecOf(spec));
            var pose = new CameraPose(first.position.ToNumerics(), first.rotation.ToNumerics(), Fov);
            var up = NumericsVector3.UnitY * spec.RobotHeight;
            Assert.That(model.Sees(pose, own.ToNumerics(), Aspect), Is.True, "the own robot's feet");
            Assert.That(model.Sees(pose, other.ToNumerics() + up, Aspect), Is.True, "the other robot's head");
        }

        [Test]
        public void AGameIsFramedWithTheFitMarginInItsTuning()
        {
            var content = Content.Default;
            var tight = new Content(new Spec(cameraFitMargin: 0.3f), content.Armory, content.Robots, content.Stages, content.Behaviors);
            var game = new Game(tight, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);
            var targets = new[] { game.Second().Position };

            var pose = MatchFraming.Frame(game, DuelSeats.FirstId, Fov, Aspect);
            var expected = new CameraFramingModel(new CameraFramingSpec(tight.Spec.CameraDistance, tight.Spec.CameraHeight, 0.3f, targetHeight: tight.Spec.RobotHeight))
                .Frame(game.First().Position, game.First().Facing, targets, Fov, Aspect, game.Stage.Spec.Width * 0.5f, game.Stage.Spec.Depth * 0.5f);

            Assert.That(Vector3.Distance(pose.position, expected.Position.ToUnity()), Is.LessThan(1e-4f));
        }

        [Test]
        public void InATwoOnTwoTheRobotIsFramedWithTheEnemyItTakesOn()
        {
            var game = new Game(
                Content.Default,
                ArenaTournament.EntrantsOf(ArenaTournament.Default.Rounds[2], RobotCatalog.BastionId, null),
                StageSpec.CrossfireId);
            var own = game.RobotOf(Career.PlayerRobotId);
            var focus = game.FocusOf(Career.PlayerRobotId);

            Assert.That(MatchFraming.TryGetSubjects(game, null, Career.PlayerRobotId, out var at, out var facing, out var other), Is.True);
            Assert.That(at, Is.EqualTo(own.Position));
            Assert.That(facing, Is.EqualTo(own.Facing));
            Assert.That(other, Is.EqualTo(focus.Position), "the locked enemy, or else the nearest one");
            Assert.That(game.AreEnemies(Career.PlayerRobotId, focus.Id), Is.True, "the ally is never the one framed");

            var pose = MatchFraming.Frame(game, Career.PlayerRobotId, Fov, Aspect);
            var expected = new CameraFramingModel(MatchFraming.SpecOf(game.Content.Spec))
                .Frame(own.Position, own.Facing, new[] { focus.Position }, Fov, Aspect, game.Stage.Spec.Width * 0.5f, game.Stage.Spec.Depth * 0.5f);
            Assert.That(Vector3.Distance(pose.position, expected.Position.ToUnity()), Is.LessThan(1e-4f));
        }

        [Test]
        public void TheCoreRigPutsTheCameraWhereFrameSays()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            var camera = new GameObject("CameraRigTest").AddComponent<Camera>();
            try
            {
                var rig = camera.gameObject.AddComponent<CameraRig>();

                MatchFraming.Follow(rig, game, () => null, () => DuelSeats.FirstId);
                Assert.That(rig.Snap(), Is.True);

                Assert.That(rig.FollowsGroup, Is.True);
                Assert.That(rig.FramingSource, Is.EqualTo(CameraRig.GivenSource));
                Assert.That(rig.FramingSpec.Distance, Is.EqualTo(game.Content.Spec.CameraDistance));
                var pose = MatchFraming.Frame(game, DuelSeats.FirstId, camera.fieldOfView, camera.aspect);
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

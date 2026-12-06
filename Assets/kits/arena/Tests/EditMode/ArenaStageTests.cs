using System;
using System.Collections.Generic;
using Arena.Core;
using Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arena.Tests
{
    public sealed class ArenaStageTests
    {
        private ArenaStage _stage;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }
        }

        [Test]
        public void WithNothingToSwapInTheStageIsBuiltFromStandInBoxesStretchedToTheMap()
        {
            var game = LookTests.Duel(StageSpec.PillarsId);

            _stage = ArenaStage.Create(game, new Look());

            Assert.That(_stage.name, Is.EqualTo(ArenaStage.StageName));
            Assert.That(_stage.Floor.localPosition, Is.EqualTo(ArenaStage.ToUnity(game.Stage.Floor.Center)));
            Assert.That(_stage.Floor.localScale, Is.EqualTo(ArenaStage.ToUnity(game.Stage.Floor.Size)));
            Assert.That(_stage.Walls, Has.Count.EqualTo(game.Stage.Walls.Count));
            Assert.That(_stage.Obstacles, Has.Count.EqualTo(game.Stage.Obstacles.Count));
            AssertBlocks(_stage.Walls, game.Stage.Walls, ArenaStage.WallColor);
            AssertBlocks(_stage.Obstacles, game.Stage.Obstacles, ArenaStage.ObstacleColor);

            Assert.That(_stage.Robots, Has.Count.EqualTo(2));
            var body = _stage.Robots[0].Find(ArenaStage.BodyName);
            Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
            Assert.That(body.localScale, Is.EqualTo(new Vector3(
                Spec.DefaultRobotRadius / StandInShapes.BuiltinCapsuleRadius,
                Spec.DefaultRobotHeight / StandInShapes.BuiltinCapsuleHeight,
                Spec.DefaultRobotRadius / StandInShapes.BuiltinCapsuleRadius)));
            Assert.That(body.localPosition, Is.EqualTo(new Vector3(0f, Spec.DefaultRobotHeight / 2f, 0f)), "the capsule stands on its feet");
            Assert.That(_stage.Robots[0].Find(ArenaStage.FacingName).GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.FacingColor));
            Assert.That(_stage.Robots[0].localPosition, Is.EqualTo(ArenaStage.ToUnity(game.First.Position)));
            Assert.That(_stage.Robots[1].localPosition, Is.EqualTo(ArenaStage.ToUnity(game.Second.Position)));
            Assert.That(_stage.Shots, Is.Empty, "no shot flies before the match starts");
            Assert.That(_stage.GetComponentsInChildren<Collider>(), Is.Empty, "the collisions live in GameKit.World");
        }

        [Test]
        public void TheRobotsFaceEachOtherFromTheStart()
        {
            var game = LookTests.Duel(StageSpec.OpenId);

            _stage = ArenaStage.Create(game, null);

            var toSecond = _stage.Robots[1].position - _stage.Robots[0].position;
            Assert.That(Vector3.Angle(_stage.Robots[0].forward, toSecond), Is.LessThan(1f));
            Assert.That(Vector3.Angle(_stage.Robots[1].forward, -toSecond), Is.LessThan(1f));
        }

        [Test]
        public void SyncMovesTheShotsAndHidesTheOnesThatAreGone()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            game.Start();
            _stage = ArenaStage.Create(game, null);

            LookTests.Fire(game);
            _stage.Sync(game);

            var shot = game.Projectiles[0];
            Assert.That(_stage.Shots, Has.Count.EqualTo(game.Projectiles.Count));
            Assert.That(_stage.Shots[0].gameObject.activeSelf, Is.True);
            Assert.That(_stage.Shots[0].localPosition, Is.EqualTo(ArenaStage.ToUnity(shot.Position)));
            Assert.That(_stage.Shots[0].localScale, Is.EqualTo(Vector3.one * (shot.HitRadius * 2f)));
            Assert.That(_stage.Shots[0].Find(ArenaStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.FirstShotColor));

            for (var i = 0; i < 400 && game.Projectiles.Count > 0; i++)
            {
                game.Step(InputFrame.None, InputFrame.None, 0.02f);
            }

            Assert.That(game.Projectiles, Is.Empty, "the bomb lands or runs out");
            _stage.Sync(game);
            Assert.That(_stage.Shots[0].gameObject.activeSelf, Is.False, "the piece is kept hidden for the next shot");
        }

        [Test]
        public void TheHealthBarsFaceTheGivenCameraEvenWhenItIsNotTheMainCamera()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            game.Start();
            _stage = ArenaStage.Create(game, null);
            var camera = new GameObject("UntaggedCamera").AddComponent<Camera>();
            try
            {
                camera.transform.rotation = Quaternion.LookRotation(new Vector3(1f, -0.5f, 0f), Vector3.up);

                _stage.Sync(game, camera);

                var bar = _stage.Robots[0].Find(ArenaStage.BarName);
                Assert.That(Vector3.Angle(bar.forward, Vector3.right), Is.LessThan(0.01f), "the bar turns to the camera's flat facing");

                _stage.Sync(game);
                Assert.That(Quaternion.Angle(bar.rotation, Quaternion.identity), Is.LessThan(0.01f), "with no camera the bar is not turned");
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void SyncShowsTheHealthLeftAndTintsAKnockedDownRobot()
        {
            var game = LookTests.Duel(StageSpec.OpenId);
            game.Start();
            _stage = ArenaStage.Create(game, null);

            game.Second.Health.TakeDamage(game.Second.Health.Max / 2);
            game.DownOf(Game.SecondId).Hit(Spec.DefaultDownMax * 10f);
            _stage.Sync(game);

            var bar = _stage.Robots[1].Find(ArenaStage.BarName);
            Assert.That(bar.localScale.x, Is.EqualTo((float)game.Second.Health.Current / game.Second.Health.Max).Within(1e-5f));
            Assert.That(game.DownOf(Game.SecondId).IsDowned, Is.True);
            Assert.That(_stage.Robots[1].Find(ArenaStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.DownedColor));
            Assert.That(_stage.Robots[0].Find(ArenaStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.FirstColor));
        }

        [Test]
        public void AStageBuiltForAnotherMapDoesNotFit()
        {
            _stage = ArenaStage.Create(LookTests.Duel(StageSpec.OpenId), null);
            var other = LookTests.Duel(StageSpec.PillarsId);

            Assert.That(_stage.Fits(LookTests.Duel(StageSpec.OpenId)), Is.True);
            Assert.That(_stage.Fits(other), Is.False, "the pillars have obstacles the open stage has not");
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
            Assert.Throws<ArgumentNullException>(() => ArenaStage.Create(null, null));
            Assert.Throws<ArgumentNullException>(() => _stage.Fits(null));
        }

        [Test]
        public void AStageBuiltForOtherRobotsDoesNotFit()
        {
            _stage = ArenaStage.Create(LookTests.Duel(StageSpec.OpenId), null);
            var swapped = new Game(Content.Default, RobotCatalog.SwiftId, RobotCatalog.BastionId, StageSpec.OpenId);
            var wider = new Game(
                new Content(new Spec(robotRadius: 0.6f), PartCatalog.Default, RobotCatalog.Default, StageSpec.Defaults),
                RobotCatalog.BastionId,
                RobotCatalog.SwiftId,
                StageSpec.OpenId);

            Assert.That(_stage.Fits(swapped), Is.False, "a swapped-in prefab is picked by the robot id");
            Assert.That(_stage.Fits(wider), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(wider));
        }

        [Test]
        public void TheVectorsRoundTripBetweenUnityAndNumerics()
        {
            var v = new System.Numerics.Vector3(1.5f, -2f, 3.25f);

            Assert.That(ArenaStage.ToNumerics(ArenaStage.ToUnity(v)), Is.EqualTo(v));
            Assert.That(ArenaStage.ColorOf(Game.FirstId), Is.EqualTo(ArenaStage.FirstColor));
            Assert.That(ArenaStage.ColorOf(Game.SecondId), Is.EqualTo(ArenaStage.SecondColor));
        }

        private static void AssertBlocks(IReadOnlyList<Transform> pieces, IReadOnlyList<StageBox> boxes, Color color)
        {
            for (var i = 0; i < boxes.Count; i++)
            {
                Assert.That(pieces[i].localPosition, Is.EqualTo(ArenaStage.ToUnity(boxes[i].Center)));
                Assert.That(pieces[i].localScale, Is.EqualTo(ArenaStage.ToUnity(boxes[i].Size)));
                var body = pieces[i].Find(ArenaStage.BodyName);
                Assert.That(body.localScale, Is.EqualTo(Vector3.one), "the block is a unit box stretched by its root");
                Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(color));
                Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            }
        }
    }
}

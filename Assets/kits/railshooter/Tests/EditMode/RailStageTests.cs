using System;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RailShooter.Tests
{
    public sealed class RailStageTests
    {
        private RailStage _stage;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }
        }

        [Test]
        public void EachRingStandsWhereTheStageSaysOnThePath()
        {
            var game = Content.Default.NewGame(StageCatalog.OpeningId);

            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);

            Assert.That(_stage.Rings, Has.Count.EqualTo(game.Stage.Rings.Count));
            for (var i = 0; i < game.Stage.Rings.Count; i++)
            {
                var ring = game.Stage.Rings[i];
                var want = game.Runner.Path.PoseAt(ring.At).ToWorld(ring.Offset, 0f).ToUnity();
                Assert.That(Vector3.Distance(_stage.Rings[i].localPosition, want), Is.LessThan(1e-3f), "ring " + i);
                Assert.That(_stage.Rings[i].localScale.x, Is.EqualTo(game.Spec.RingRadius).Within(1e-5f));
            }
        }

        [Test]
        public void GuidesLineThePathAtTheViewSpacingBelowIt()
        {
            var game = TestGames.Straight();
            var view = new ViewSpec(guideSpacing: 100f, guideDrop: 5f);

            _stage = RailStage.Create(game, new Look(), view);

            var length = game.Runner.Path.Length;
            Assert.That(_stage.Guides, Has.Count.EqualTo(Mathf.FloorToInt(length / 100f) + 1));
            Assert.That(_stage.Guides[1].localPosition.z, Is.EqualTo(100f).Within(1e-2f));
            Assert.That(_stage.Guides[1].localPosition.y, Is.EqualTo(-5f).Within(1e-3f));
        }

        [Test]
        public void GuidesStopAtTheLimit()
        {
            _stage = RailStage.Create(TestGames.Straight(), new Look(), new ViewSpec(guideSpacing: 0.01f));

            Assert.That(_stage.Guides, Has.Count.EqualTo(RailStage.MaxGuides));
        }

        [Test]
        public void TheShipAndTheAimSitWhereTheGameHasThem()
        {
            var game = TestGames.Straight();
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);
            var aim = new InputFrame(new System.Numerics.Vector2(1f, 0.5f), new System.Numerics.Vector2(0f, 1f), false, false, false, false);
            TestGames.Run(game, aim, 0.5f);
            var facing = Quaternion.Euler(0f, 30f, 0f);

            _stage.Sync(game, facing, TestGames.Step);

            Assert.That(Vector3.Distance(_stage.Ship.localPosition, game.ShipPosition.ToUnity()), Is.LessThan(1e-4f));
            Assert.That(Vector3.Dot(_stage.Ship.forward, Vector3.forward), Is.GreaterThan(0.999f), "the ship flies along the path");
            Assert.That(Vector3.Distance(_stage.Aim.localPosition, game.AimPosition.ToUnity()), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(_stage.Aim.localRotation, facing), Is.LessThan(0.01f), "the aim faces the camera");
        }

        [Test]
        public void ATargetGetsAPieceWhileItIsInTheGame()
        {
            var game = TestGames.Straight();
            var target = game.AddTarget(new System.Numerics.Vector3(2f, 1f, 50f), 1.5f, 3);
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);

            var piece = _stage.PieceFor(target);
            Assert.That(piece, Is.Not.Null);
            Assert.That(piece.localPosition, Is.EqualTo(new Vector3(2f, 1f, 50f)));
            Assert.That(piece.localScale.x, Is.EqualTo(1.5f));

            game.RemoveTarget(target);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(_stage.PieceFor(target), Is.Null);
            Assert.That(_stage.TargetCount, Is.EqualTo(0));
            Assert.That(piece == null, Is.True, "the piece was destroyed");
        }

        [Test]
        public void AShotGetsAPieceUntilItRunsOut()
        {
            var game = TestGames.Straight();
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);

            game.Step(TestGames.Shoot, TestGames.Step);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(_stage.ShotCount, Is.EqualTo(1));
            var piece = _stage.PieceFor(game.Shots[0]);
            Assert.That(Vector3.Distance(piece.localPosition, game.Shots[0].Position.ToUnity()), Is.LessThan(1e-4f));

            TestGames.Run(game, InputFrame.None, (game.Spec.ShotRange / game.Spec.ShotSpeed) + 0.1f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(game.Shots, Is.Empty);
            Assert.That(_stage.ShotCount, Is.EqualTo(0));
        }

        [Test]
        public void AnEnemyShotGetsAPieceUntilItRunsOut()
        {
            var game = TestGames.Straight();
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);
            game.FireEnemyShot(new System.Numerics.Vector3(0f, 0f, 60f), new System.Numerics.Vector3(0f, 0f, -1f), 0.5f, 1, 0.5f);

            _stage.Sync(game, Quaternion.identity, TestGames.Step);
            Assert.That(_stage.EnemyShotCount, Is.EqualTo(1));

            TestGames.Run(game, InputFrame.None, 0.6f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);
            Assert.That(_stage.EnemyShotCount, Is.EqualTo(0));
        }

        [Test]
        public void LockMarksAreDrawnOnTheMarkedTargetsUntilTheShotIsLetGo()
        {
            var game = TestGames.Straight();
            var target = game.AddTarget(new System.Numerics.Vector3(0f, 0f, 40f), 1f, 100);
            _stage = RailStage.Create(game, new Look(), new ViewSpec(lockMarkMargin: 1.8f));
            var facing = Quaternion.Euler(10f, 0f, 0f);

            TestGames.Run(game, TestGames.Shoot, 0.4f);
            _stage.Sync(game, facing, TestGames.Step);

            Assert.That(game.Marked, Has.Count.EqualTo(1));
            var mark = _stage.LockMarks[0];
            Assert.That(mark.gameObject.activeSelf, Is.True);
            Assert.That(mark.localPosition, Is.EqualTo(target.Position.ToUnity()));
            Assert.That(mark.localScale.x, Is.EqualTo(target.Radius * 1.8f).Within(1e-5f), "the mark takes the view's margin");
            Assert.That(Quaternion.Angle(mark.localRotation, facing), Is.LessThan(0.01f));

            game.Step(InputFrame.None, TestGames.Step);
            _stage.Sync(game, facing, TestGames.Step);

            Assert.That(game.Marked, Is.Empty);
            Assert.That(mark.gameObject.activeSelf, Is.False, "letting go clears the marks");
        }

        [Test]
        public void TheShipSpinsAndLightensWhileItRolls()
        {
            var game = TestGames.Straight();
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);
            var tint = _stage.Ship.Find(RailStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>();

            game.Step(TestGames.RollOnly, TestGames.Step);
            _stage.Sync(game, Quaternion.identity, game.Spec.RollSeconds * 0.25f);

            Assert.That(game.IsRolling, Is.True);
            Assert.That(tint.Color, Is.EqualTo(RailStage.RollColor));
            Assert.That(Vector3.Angle(_stage.Ship.up, Vector3.up), Is.EqualTo(90f).Within(0.5f), "a quarter of the roll turns the ship a quarter");

            TestGames.Run(game, InputFrame.None, game.Spec.RollSeconds + 0.1f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(tint.Color, Is.EqualTo(RailStage.ShipColor));
            Assert.That(Vector3.Angle(_stage.Ship.up, Vector3.up), Is.LessThan(0.5f));
        }

        [Test]
        public void TheRollTurnsTheShipAsManyTimesAsTheViewSays()
        {
            var game = TestGames.Straight();
            _stage = RailStage.Create(game, new Look(), new ViewSpec(rollTurns: 2f));

            game.Step(TestGames.RollOnly, TestGames.Step);
            _stage.Sync(game, Quaternion.identity, game.Spec.RollSeconds * 0.25f);

            Assert.That(Vector3.Angle(_stage.Ship.up, Vector3.up), Is.EqualTo(180f).Within(0.5f), "two turns a roll turn the ship half over in a quarter");
        }

        [Test]
        public void ARollOfNoTurnsLeavesTheShipUpright()
        {
            var game = TestGames.Straight();
            _stage = RailStage.Create(game, new Look(), new ViewSpec(rollTurns: 0f));

            game.Step(TestGames.RollOnly, TestGames.Step);
            _stage.Sync(game, Quaternion.identity, game.Spec.RollSeconds * 0.25f);

            Assert.That(game.IsRolling, Is.True);
            Assert.That(Vector3.Angle(_stage.Ship.up, Vector3.up), Is.LessThan(0.5f));
        }

        [Test]
        public void TheStandInAimIsAsWideAsTheViewSays()
        {
            _stage = RailStage.Create(TestGames.Straight(), new Look(), new ViewSpec(aimSize: 3f));

            var frame = _stage.Aim.Find(RailStage.BodyName);
            Assert.That(frame.Find("Top").localPosition.y, Is.EqualTo(1.5f).Within(1e-5f));
            Assert.That(frame.Find("Left").localPosition.x, Is.EqualTo(-1.5f).Within(1e-5f));
        }

        [Test]
        public void ThereIsNoBossBodyWithoutAnEntryForTheBoss()
        {
            var game = TestGames.BossAtOnce();
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);
            TestGames.Run(game, InputFrame.None, 1.2f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(game.Boss, Is.Not.Null);
            Assert.That(_stage.BossBody, Is.Null);
            Assert.That(_stage.transform.Find(RailStage.BossName), Is.Null);
        }

        [Test]
        public void RefusesWhatItCannotDraw()
        {
            Assert.Throws<ArgumentNullException>(() => RailStage.Create(null, new Look(), ViewSpec.Default));
            Assert.Throws<ArgumentNullException>(() => RailStage.Create(TestGames.Straight(), new Look(), null));
            _stage = RailStage.Create(TestGames.Straight(), null, ViewSpec.Default);
            Assert.Throws<ArgumentNullException>(() => _stage.Sync(null, Quaternion.identity, 0f));
        }
    }
}

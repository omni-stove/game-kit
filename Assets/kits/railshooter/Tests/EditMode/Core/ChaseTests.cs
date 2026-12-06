using System;
using System.Numerics;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class ChaseTests
    {
        private const float _step = 1f / 60f;

        private static readonly Vector3[] _straightPoints = { Vector3.Zero, new Vector3(0f, 0f, 1000f) };
        private static readonly float[] _straightSpeeds = { 10f };

        [Test]
        public void TheCameraIsBehindAndAboveTheShipLookingAlongThePath()
        {
            var view = new ViewSpec(cameraDistance: 10f, cameraHeight: 2f, cameraLookAhead: 30f, cameraFollow: 0f);
            var game = StraightGame();
            var chase = new Chase(view, game.Spec);
            chase.Snap(game);

            var pose = chase.Pose(game);

            Assert.That(pose.Position.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(pose.Position.Y, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(pose.Position.Z, Is.EqualTo(-10f).Within(1e-4f));
            Assert.That(pose.Forward.Z, Is.GreaterThan(0.99f));
            Assert.That(pose.Up.Y, Is.GreaterThan(0.99f), "the camera is level while the ship stays still");
            Assert.That(pose.Right.X, Is.GreaterThan(0.99f));
        }

        [Test]
        public void TheCameraFollowsPartOfTheShipsSideMove()
        {
            var game = StraightGame();
            var chase = new Chase(new ViewSpec(cameraFollow: 0.5f), game.Spec);
            for (var i = 0; i < 60; i++)
            {
                game.Step(new InputFrame(new Vector2(1f, 0f), Vector2.Zero, false, false, false, false), _step);
            }

            var pose = chase.Pose(game);

            Assert.That(pose.Position.X, Is.EqualTo(game.Ship.Offset.X * 0.5f).Within(1e-3f));
        }

        [Test]
        public void MovingRightTiltsTheCameraRightAfterADelay()
        {
            var game = StraightGame();
            var view = new ViewSpec(cameraTiltDegrees: 20f, cameraTiltSeconds: 0.25f);
            var chase = new Chase(view, game.Spec);
            chase.Snap(game);

            MoveRight(game, chase);
            var first = chase.TiltDegrees;
            for (var i = 0; i < 59; i++)
            {
                MoveRight(game, chase);
            }

            Assert.That(first, Is.GreaterThan(0f));
            Assert.That(first, Is.LessThan(20f * 0.2f), "the first step only starts the tilt");
            Assert.That(chase.TiltDegrees, Is.EqualTo(20f).Within(0.5f), "a second of moving settles on the full tilt");
            var pose = chase.Pose(game);
            Assert.That(pose.Up.X, Is.GreaterThan(0f), "the top of the view leans to the right, so its right side goes down");
            Assert.That(pose.Right.Y, Is.LessThan(0f));
        }

        [Test]
        public void StoppingLetsTheTiltSettleBack()
        {
            var game = StraightGame();
            var chase = new Chase(new ViewSpec(cameraTiltSeconds: 0.1f), game.Spec);
            chase.Snap(game);
            for (var i = 0; i < 30; i++)
            {
                MoveRight(game, chase);
            }

            for (var i = 0; i < 120; i++)
            {
                game.Step(InputFrame.None, _step);
                chase.Step(game, _step);
            }

            Assert.That(chase.TiltDegrees, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void WithNoDelayTheTiltFollowsAtOnce()
        {
            var game = StraightGame();
            var chase = new Chase(new ViewSpec(cameraTiltDegrees: 10f, cameraTiltSeconds: 0f), game.Spec);
            chase.Snap(game);

            game.Step(new InputFrame(new Vector2(-1f, 0f), Vector2.Zero, false, false, false, false), _step);
            chase.Step(game, _step);

            Assert.That(chase.TiltDegrees, Is.EqualTo(-10f).Within(1e-3f));
        }

        [Test]
        public void SnapDropsTheTilt()
        {
            var game = StraightGame();
            var chase = new Chase(ViewSpec.Default, game.Spec);
            chase.Snap(game);
            MoveRight(game, chase);

            chase.Snap(game);

            Assert.That(chase.TiltDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void RefusesWhatItCannotFollow()
        {
            Assert.Throws<ArgumentNullException>(() => new Chase(null, Spec.Default));
            Assert.Throws<ArgumentNullException>(() => new Chase(ViewSpec.Default, null));
            var chase = new Chase(ViewSpec.Default, Spec.Default);
            Assert.Throws<ArgumentNullException>(() => chase.Snap(null));
            Assert.Throws<ArgumentNullException>(() => chase.Pose(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => chase.Step(StraightGame(), 0f));
        }

        private static void MoveRight(Game game, Chase chase)
        {
            game.Step(new InputFrame(new Vector2(1f, 0f), Vector2.Zero, false, false, false, false), _step);
            chase.Step(game, _step);
        }

        // 右へ全速で 1 秒動いても矩形の端に着かないよう、横の幅を広く取る。
        private static Game StraightGame()
        {
            var spec = new Spec(areaHalfWidth: 100f);
            return new Game(spec, new RailPath("line", _straightPoints, _straightSpeeds));
        }
    }
}

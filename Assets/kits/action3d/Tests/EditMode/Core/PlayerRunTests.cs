using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // 期待値は Spec の値から出し、既定値を変えてもテストを書き直さずに済むようにする。
    public sealed class PlayerRunTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Spec _spec = Spec.Default;

        private static float Dt => _spec.StepSeconds;

        internal static InputFrame Move(float right, float forward, float cameraYaw = 0f)
        {
            return new InputFrame(new Vector2(right, forward), cameraYaw, false, false);
        }

        // 床の上に立たせ、1 刻み進めて足場に着いた状態にする。
        internal static Player Standing(Spec spec, Stage stage, Vector3 feet)
        {
            var player = new Player(spec, feet);
            player.Step(InputFrame.None, stage);
            Assert.That(player.Grounded, Is.True);
            return player;
        }

        [TestCase(0f, 1f, 90f, 1f, 0f, 90f)]
        [TestCase(1f, 0f, 0f, 1f, 0f, 90f)]
        [TestCase(0f, 1f, 180f, 0f, -1f, 180f)]
        [TestCase(-1f, 0f, 0f, -1f, 0f, -90f)]
        [TestCase(0f, -1f, -90f, 1f, 0f, 90f)]
        public void TheStickIsTurnedByTheCameraYaw(float right, float forward, float cameraYaw, float worldX, float worldZ, float facing)
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);

            player.Step(Move(right, forward, cameraYaw), stage);

            var speed = _spec.Acceleration * Dt;
            Assert.That(player.Facing, Is.EqualTo(facing).Within(_tolerance));
            Assert.That(player.Velocity.X, Is.EqualTo(worldX * speed).Within(_tolerance));
            Assert.That(player.Velocity.Z, Is.EqualTo(worldZ * speed).Within(_tolerance));
            Assert.That(player.Velocity.Y, Is.EqualTo(0f));
            Assert.That(player.Feet.X, Is.EqualTo(worldX * speed * Dt).Within(_tolerance));
            Assert.That(player.Feet.Z, Is.EqualTo(worldZ * speed * Dt).Within(_tolerance));
        }

        [Test]
        public void RunningSettlesAtTheRunSpeed()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);
            var steps = (int)Math.Ceiling(_spec.RunSpeed / (_spec.Acceleration * Dt)) + 2;

            for (var i = 0; i < steps; i++)
            {
                player.Step(Move(0f, 1f), stage);
            }

            Assert.That(player.Speed, Is.EqualTo(_spec.RunSpeed));
        }

        [Test]
        public void AHalfTiltRunsAtHalfTheSpeed()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);

            for (var i = 0; i < 120; i++)
            {
                player.Step(Move(0f, 0.5f), stage);
            }

            Assert.That(player.Speed, Is.EqualTo(_spec.RunSpeed / 2f));
        }

        [Test]
        public void LettingGoSlowsDownByTheDeceleration()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);
            for (var i = 0; i < 120; i++)
            {
                player.Step(Move(0f, 1f), stage);
            }

            player.Step(InputFrame.None, stage);

            Assert.That(player.Speed, Is.EqualTo(_spec.RunSpeed - (_spec.Deceleration * Dt)).Within(_tolerance));
            Assert.That(player.Facing, Is.EqualTo(0f));
        }

        [Test]
        public void WhileRunningTheFacingTurnsNoFasterThanTheTurnSpeed()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);
            for (var i = 0; i < 120; i++)
            {
                player.Step(Move(0f, 1f), stage);
            }

            player.Step(Move(1f, 0f), stage);

            Assert.That(player.Facing, Is.EqualTo(_spec.TurnDegreesPerSecond * Dt).Within(_tolerance));

            for (var i = 0; i < 120; i++)
            {
                player.Step(Move(1f, 0f), stage);
            }

            Assert.That(player.Facing, Is.EqualTo(90f).Within(_tolerance));
        }

        [Test]
        public void TurningTheLongWayRoundTakesTheShortSideAcrossMinus180()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);
            for (var i = 0; i < 120; i++)
            {
                player.Step(Move(0f, -1f, 10f), stage);
            }

            Assert.That(player.Facing, Is.EqualTo(-170f).Within(_tolerance));

            // -170 度から 170 度へは、-180 を越えて 20 度回るのが近い。越えた先は 180 側の値で持つ。
            player.Step(Move(0f, -1f, -10f), stage);

            Assert.That(player.Facing, Is.EqualTo(-170f - (_spec.TurnDegreesPerSecond * Dt) + 360f).Within(_tolerance));
        }

        [Test]
        public void InTheAirTheAccelerationIsScaledByAirControl()
        {
            var stage = Stages.Floor();
            var player = new Player(_spec, new Vector3(0f, 10f, 0f));

            player.Step(Move(0f, 1f), stage);

            Assert.That(player.Grounded, Is.False);
            Assert.That(player.Speed, Is.EqualTo(_spec.Acceleration * _spec.AirControl * Dt).Within(_tolerance));
        }

        [Test]
        public void AWallStopsTheBodyAtItsFace()
        {
            var stage = Stages.Floor(Stages.Box(2f, 0f, -5f, 3f, 5f, 5f));
            var player = Standing(_spec, stage, Vector3.Zero);

            for (var i = 0; i < 60; i++)
            {
                player.Step(Move(1f, 0f), stage);
            }

            Assert.That(player.Box.Max.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(player.Contacts & BoxContacts.Sides, Is.EqualTo(BoxContacts.Right));
            Assert.That(player.Grounded, Is.True);
        }

        [Test]
        public void AlongAWallTheBodySlidesOnTheOtherAxis()
        {
            var stage = Stages.Floor(Stages.Box(2f, 0f, -50f, 3f, 5f, 50f));
            var player = Standing(_spec, stage, new Vector3(2f - _spec.BodyRadius, 0f, 0f));

            // 斜め前へ 45 度。壁に当たる X は止まり、Z だけ進む。
            for (var i = 0; i < 30; i++)
            {
                player.Step(Move(1f, 1f), stage);
            }

            Assert.That(player.Box.Max.X, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(player.Feet.Z, Is.GreaterThan(0.5f));
        }

        [Test]
        public void AdvanceGivesThePressOnlyToTheFirstStep()
        {
            var stage = Stages.Floor();
            var player = Standing(new Spec(airJumps: 1), stage, Vector3.Zero);

            var events = player.Advance(new InputFrame(Vector2.Zero, 0f, true, true), stage, 3);

            Assert.That(events & PlayerEvent.Jumped, Is.EqualTo(PlayerEvent.Jumped));
            Assert.That(events & PlayerEvent.DoubleJumped, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.AirJumpsLeft, Is.EqualTo(1));
        }

        [Test]
        public void APressInAFrameWithNoStepsIsKeptByTheLatchForTheNextStep()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);
            var latch = new ButtonLatch();
            latch.Add(new InputFrame(Vector2.Zero, 0f, true, true).Presses);

            Assert.That(player.Advance(new InputFrame(Vector2.Zero, 0f, true, true), stage, 0), Is.EqualTo(PlayerEvent.None));
            var now = new InputFrame(Vector2.Zero, 0f, false, false);
            latch.Add(now.Presses);
            var events = player.Advance(now.WithPresses(latch.TakePresses()), stage, 1);

            Assert.That(events & PlayerEvent.Jumped, Is.EqualTo(PlayerEvent.Jumped));
        }

        [Test]
        public void ANegativeStepCountIsRefused()
        {
            var stage = Stages.Floor();
            var player = Standing(_spec, stage, Vector3.Zero);

            Assert.Throws<ArgumentOutOfRangeException>(() => player.Advance(InputFrame.None, stage, -1));
        }
    }
}

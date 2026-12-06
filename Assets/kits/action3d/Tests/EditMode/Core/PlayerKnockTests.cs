using System;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class PlayerKnockTests
    {
        private static Player Standing(Stage stage)
        {
            var player = new Player(Spec.Default, Vector3.Zero);
            player.Step(InputFrame.None, stage);
            Assert.That(player.Grounded, Is.True);
            return player;
        }

        [Test]
        public void AKnockSendsTheBodyAwayAndIgnoresTheStickForItsLockTime()
        {
            var stage = Stages.Floor();
            var player = Standing(stage);

            player.Knock(new Vector3(0f, 0f, -2f), 6f, 4f, 0.25f);

            Assert.That(player.Facing, Is.EqualTo(180f).Within(1e-3f));
            Assert.That(player.Speed, Is.EqualTo(6f));
            Assert.That(player.VerticalSpeed, Is.EqualTo(4f));
            Assert.That(player.Grounded, Is.False);

            // 0.25 秒 (15 刻み) の間は前へ倒しても向きも速さも変わらない。
            for (var i = 0; i < 14; i++)
            {
                player.Step(PlayerRunTests.Move(0f, 1f), stage);
            }

            Assert.That(player.Facing, Is.EqualTo(180f).Within(1e-3f));
            Assert.That(player.Speed, Is.EqualTo(6f));
            Assert.That(player.Feet.Z, Is.LessThan(-1f));
        }

        [Test]
        public void AKnockWithoutAHorizontalDirectionKeepsTheFacing()
        {
            var player = Standing(Stages.Floor());

            player.Knock(new Vector3(0f, 1f, 0f), 6f, 4f, 0.25f);

            Assert.That(player.Facing, Is.EqualTo(0f));
        }

        [Test]
        public void ABounceRisesAtItsSpeedEvenWithoutHoldingJumpAndGivesTheAirJumpsBack()
        {
            var stage = Stages.Floor();
            var player = new Player(Spec.Default, new Vector3(0f, 5f, 0f));
            player.Step(new InputFrame(Vector2.Zero, 0f, true, true), stage);
            Assert.That(player.AirJumpsLeft, Is.EqualTo(0));

            player.Bounce(10f);
            Assert.That(player.AirJumpsLeft, Is.EqualTo(Spec.Default.AirJumps));
            player.Step(InputFrame.None, stage);

            // ジャンプを押していなくても上昇は弱まらず、重力の分だけ減る。
            Assert.That(player.VerticalSpeed, Is.EqualTo(10f - (Spec.Default.Gravity * Spec.Default.StepSeconds)).Within(1e-4f));
        }

        [Test]
        public void RestartingForgetsTheCheckpointOfTheLastStage()
        {
            var flag = new Checkpoint("flag", Stages.Box(-1f, 0f, -1f, 1f, 2f, 1f), new Vector3(0f, 0f, 0f));
            var stage = Stages.Of(new[] { Stages.Ground }, null, new[] { flag });
            var player = new Player(Spec.Default, Vector3.Zero);
            player.Step(InputFrame.None, stage);
            Assert.That(player.LastCheckpoint, Is.SameAs(flag));

            player.Restart(new Vector3(5f, 0f, 5f), 90f);

            Assert.That(player.LastCheckpoint, Is.Null);
            Assert.That(player.Feet.X, Is.EqualTo(5f).Within(1e-5f));
            Assert.That(player.Feet.Y, Is.EqualTo(0f));
            Assert.That(player.Feet.Z, Is.EqualTo(5f).Within(1e-5f));
            Assert.That(player.Facing, Is.EqualTo(90f));
            Assert.That(player.Events, Is.EqualTo(PlayerEvent.None));
        }

        [Test]
        public void KnocksAndBouncesThatAreNotFiniteAreRefused()
        {
            var player = new Player(Spec.Default, Vector3.Zero);

            Assert.Throws<ArgumentOutOfRangeException>(() => player.Knock(new Vector3(float.NaN, 0f, 0f), 1f, 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Knock(Vector3.UnitX, -1f, 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Bounce(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Restart(Vector3.Zero, float.NaN));
        }
    }
}

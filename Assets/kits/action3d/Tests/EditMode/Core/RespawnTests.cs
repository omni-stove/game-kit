using System;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class RespawnTests
    {
        private const float _tolerance = 1e-3f;

        private static readonly Vector3 _start = new Vector3(-20f, 0f, 0f);

        private static readonly Vector3 _checkpointFeet = new Vector3(-5f, 0f, 0f);

        private static Checkpoint Flag()
        {
            return new Checkpoint("flag", Stages.Box(-6f, 0f, -1f, -4f, 2f, 1f), _checkpointFeet);
        }

        private static void AssertFeetAt(Player player, Vector3 feet)
        {
            Assert.That(player.Feet.X, Is.EqualTo(feet.X).Within(_tolerance));
            Assert.That(player.Feet.Y, Is.EqualTo(feet.Y).Within(_tolerance));
            Assert.That(player.Feet.Z, Is.EqualTo(feet.Z).Within(_tolerance));
        }

        // 崖の先 (x > 0) の空中に置いて、落ちて始め直すまで進める。
        private static PlayerEvent FallOffTheLedge(Player player, Stage stage)
        {
            player.Place(new Vector3(5f, 0f, 0f));
            for (var i = 0; i < 600; i++)
            {
                var events = player.Step(InputFrame.None, stage);
                if ((events & PlayerEvent.Respawned) != 0)
                {
                    return events;
                }

                Assert.That(player.Feet.Y, Is.GreaterThanOrEqualTo(Stages.FallLimit));
            }

            Assert.Fail("the body never fell below the fall limit");
            return PlayerEvent.None;
        }

        [Test]
        public void FallingBelowTheLimitBeforeAnyCheckpointGoesBackToTheStart()
        {
            var stage = Stages.Of(new[] { Stages.Ledge }, _start, null, new[] { Flag() });
            var player = new Player(Spec.Default, _start);

            FallOffTheLedge(player, stage);

            Assert.That(player.LastCheckpoint, Is.Null);
            AssertFeetAt(player, _start);
            Assert.That(player.Velocity, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void FallingBelowTheLimitGoesBackToTheLastCheckpointTouched()
        {
            var stage = Stages.Of(new[] { Stages.Ledge }, _start, null, new[] { Flag() });
            var player = new Player(Spec.Default, _start);
            var reached = PlayerEvent.None;
            for (var i = 0; i < 300 && player.LastCheckpoint == null; i++)
            {
                reached = player.Step(PlayerRunTests.Move(1f, 0f), stage);
            }

            Assert.That(reached & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.CheckpointReached));
            Assert.That(player.LastCheckpoint.Id, Is.EqualTo("flag"));

            var events = FallOffTheLedge(player, stage);

            Assert.That(events & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.None));
            AssertFeetAt(player, _checkpointFeet);
            Assert.That(player.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(player.LastCheckpoint.Id, Is.EqualTo("flag"));
        }

        [Test]
        public void StayingInACheckpointReachesItOnlyOnce()
        {
            var stage = Stages.Of(new[] { Stages.Ledge }, _start, null, new[] { Flag() });
            var player = new Player(Spec.Default, _checkpointFeet);

            Assert.That(player.Step(InputFrame.None, stage) & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.CheckpointReached));
            Assert.That(player.Step(InputFrame.None, stage) & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.None));
        }

        [Test]
        public void StandingOnTheSeamOfTwoCheckpointsReachesOnlyOne()
        {
            var a = new Checkpoint("a", Stages.Box(-2f, 0f, -1f, 0f, 2f, 1f), new Vector3(-1f, 0f, 0f));
            var b = new Checkpoint("b", Stages.Box(0f, 0f, -1f, 2f, 2f, 1f), new Vector3(1f, 0f, 0f));
            var stage = Stages.Of(new[] { Stages.Ledge }, _start, null, new[] { a, b });
            var player = new Player(Spec.Default, new Vector3(0f, 0f, 0f));

            Assert.That(player.Step(InputFrame.None, stage) & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.CheckpointReached));
            Assert.That(player.LastCheckpoint, Is.SameAs(a));
            Assert.That(player.Step(InputFrame.None, stage) & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.Step(InputFrame.None, stage) & PlayerEvent.CheckpointReached, Is.EqualTo(PlayerEvent.None));
            Assert.That(player.LastCheckpoint, Is.SameAs(a));
        }

        [Test]
        public void ALaterCheckpointReplacesAnEarlierOne()
        {
            var second = new Checkpoint("second", Stages.Box(-3f, 0f, -1f, -2f, 2f, 1f), new Vector3(-2.5f, 0f, 0f));
            var stage = Stages.Of(new[] { Stages.Ledge }, _start, null, new[] { Flag(), second });
            var player = new Player(Spec.Default, _start);
            for (var i = 0; i < 300 && !ReferenceEquals(player.LastCheckpoint, second); i++)
            {
                player.Step(PlayerRunTests.Move(1f, 0f), stage);
            }

            FallOffTheLedge(player, stage);

            Assert.That(player.Feet.X, Is.EqualTo(-2.5f).Within(_tolerance));
            Assert.That(stage.FindCheckpoint("second"), Is.SameAs(second));
            Assert.That(stage.FindCheckpoint("missing"), Is.Null);
        }

        [Test]
        public void AStageThatWouldRespawnBelowItsLimitIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Stage(null, null, null, new Vector3(0f, -30f, 0f), Stages.FallLimit));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Stage(
                null, null, new[] { new Checkpoint("low", Stages.Box(0f, 0f, 0f, 1f, 1f, 1f), new Vector3(0f, -30f, 0f)) }, Vector3.Zero, Stages.FallLimit));
        }

        [Test]
        public void TheSameIdTwiceIsRefused()
        {
            var area = Stages.Box(0f, 0f, 0f, 1f, 1f, 1f);
            Assert.Throws<ArgumentException>(() => _ = new Stage(
                null, null, new[] { new Checkpoint("a", area, Vector3.Zero), new Checkpoint("a", area, Vector3.Zero) }, Vector3.Zero, Stages.FallLimit));

            var path = new[] { Vector3.Zero, Vector3.One };
            Assert.Throws<ArgumentException>(() => _ = new Stage(
                null, new[] { new MovingPlatform("p", Vector3.One, path, 1f), new MovingPlatform("p", Vector3.One, path, 1f) }, null, Vector3.Zero, Stages.FallLimit));
        }
    }
}

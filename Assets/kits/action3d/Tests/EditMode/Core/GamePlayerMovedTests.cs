using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class GamePlayerMovedTests
    {
        private static readonly PickupSpec _star = TestWorld.Star("a.1", 5f, 5f);

        private static readonly InputFrame _press = new InputFrame(Vector2.Zero, 0f, true, true);

        private static Game Standing(List<PlayerEvent> events)
        {
            var game = new Game(TestWorld.With(null, TestWorld.Hub(), TestWorld.Level("a", new[] { _star })));
            TestWorld.Until(game, g => g.Player.Grounded, InputFrame.None);
            game.PlayerMoved += events.Add;
            return game;
        }

        [Test]
        public void AStepWhereNothingHappensSendsNothing()
        {
            var events = new List<PlayerEvent>();
            var game = Standing(events);

            TestWorld.Frames(game, InputFrame.None, 10);

            Assert.That(events, Is.Empty);
        }

        [Test]
        public void JumpingSendsTheJumpOfThatStep()
        {
            var events = new List<PlayerEvent>();
            var game = Standing(events);

            TestWorld.Frame(game, _press);

            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0] & PlayerEvent.Jumped, Is.EqualTo(PlayerEvent.Jumped));
        }

        // Player.Events は最後の刻みの分しか持たないので、刻みごとに届かないと 1 フレームで何刻みか進めたときに跳んだのを見落とす。
        [Test]
        public void AJumpInTheFirstOfSeveralStepsInAFrameIsStillSent()
        {
            var events = new List<PlayerEvent>();
            var game = Standing(events);

            game.Step(_press, game.Spec.StepSeconds * 3f);

            Assert.That(events, Has.Some.Matches<PlayerEvent>(e => (e & PlayerEvent.Jumped) != 0));
            Assert.That(game.Player.Events & PlayerEvent.Jumped, Is.EqualTo(PlayerEvent.None), "the last step alone does not say the player jumped");
        }
    }
}

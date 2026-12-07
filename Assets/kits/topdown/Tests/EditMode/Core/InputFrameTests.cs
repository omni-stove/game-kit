using System.Numerics;
using NUnit.Framework;
using static TopDown.Core.Tests.TestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class InputFrameTests
    {
        [Test]
        public void NoneMovesNowhereAndPressesNothing()
        {
            Assert.That(InputFrame.None.Move, Is.EqualTo(Vector2.Zero));
            Assert.That(InputFrame.None.Dodge, Is.False);
            Assert.That(InputFrame.None.Attack, Is.False);
        }

        [Test]
        public void TheButtonsPassThrough()
        {
            var input = new InputFrame(new Vector2(0.2f, 0f), true, true);

            Assert.That(input.Dodge, Is.True);
            Assert.That(input.Attack, Is.True);
            Assert.That(new InputFrame(Vector2.Zero, false, true).Dodge, Is.False);
        }

        [Test]
        public void ThePressesRoundTripThroughTheirBits()
        {
            var input = new InputFrame(new Vector2(0.3f, -0.4f), true, false);

            Assert.That(input.Presses, Is.EqualTo(InputFrame.DodgePress));
            Assert.That(new InputFrame(Vector2.Zero, true, true).Presses, Is.EqualTo(InputFrame.DodgePress | InputFrame.AttackPress));
            Assert.That(InputFrame.None.Presses, Is.Zero);

            var latched = input.WithPresses(InputFrame.AttackPress);
            Assert.That(latched.Move, Is.EqualTo(input.Move));
            Assert.That(latched.Dodge, Is.False);
            Assert.That(latched.Attack, Is.True);
        }

        [Test]
        public void AStickInsideTheCircleIsKeptAsItIs()
        {
            Assert.That(new InputFrame(new Vector2(0.3f, -0.4f), false, false).Move, Is.EqualTo(new Vector2(0.3f, -0.4f)));
            Assert.That(new InputFrame(new Vector2(0f, 1f), false, false).Move, Is.EqualTo(new Vector2(0f, 1f)), "a full push is not shortened");
            Assert.That(new InputFrame(new Vector2(-1f, 0f), false, false).Move, Is.EqualTo(new Vector2(-1f, 0f)));
        }

        [Test]
        public void AStickPastTheCircleIsCutToLengthOneKeepingItsDirection()
        {
            var diagonal = new InputFrame(new Vector2(1f, 1f), false, false).Move;
            Assert.That(diagonal.Length(), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(diagonal.X, Is.EqualTo(diagonal.Y).Within(1e-6f));

            var far = new InputFrame(new Vector2(-30f, 40f), false, false).Move;
            Assert.That(far.X, Is.EqualTo(-0.6f).Within(1e-5f));
            Assert.That(far.Y, Is.EqualTo(0.8f).Within(1e-5f));

            var justPast = new InputFrame(new Vector2(1.001f, 0f), false, false).Move;
            Assert.That(justPast.X, Is.EqualTo(1f).Within(1e-6f));
        }

        [Test]
        public void ANonFiniteStickIsDropped()
        {
            Assert.That(new InputFrame(new Vector2(float.NaN, 0f), false, false).Move, Is.EqualTo(Vector2.Zero));
            Assert.That(new InputFrame(new Vector2(0f, float.PositiveInfinity), false, false).Move, Is.EqualTo(Vector2.Zero));
            Assert.That(new InputFrame(new Vector2(float.NegativeInfinity, float.NaN), true, false).Dodge, Is.True, "the buttons still count");
        }

        [TestCase(0.5f, 4f)]
        [TestCase(1f, 4f)]
        [TestCase(1f, 2.5f)]
        public void ThePlayerWalksAtTheStickTimesTheTunedSpeed(float push, float moveSpeed)
        {
            var game = Started(Make(
                new[] { new RoomSpec("long", RoomWidth, 30f, new[] { At(DummyKind, 6f, 12f) }) }, new[] { Dummy() }, new Spec(moveSpeed: moveSpeed)));
            var start = game.Player.Position.Z;

            Run(game, Move(0f, push), 1f);

            Assert.That(game.Player.Position.Z - start, Is.EqualTo(push * moveSpeed).Within(0.05f));
        }

        [Test]
        public void PushingRightWalksAlongPlusX()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }));
            var start = game.Player.Position;

            Run(game, Move(1f, 0f), 0.5f);

            Assert.That(game.Player.Position.X - start.X, Is.GreaterThan(1f));
            Assert.That(game.Player.Position.Z, Is.EqualTo(start.Z).Within(1e-4f));
            Assert.That(game.Player.Facing.X, Is.EqualTo(1f).Within(1e-4f));
        }
    }
}

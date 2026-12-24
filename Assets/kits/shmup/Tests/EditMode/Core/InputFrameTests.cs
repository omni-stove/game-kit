using System.Numerics;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class InputFrameTests
    {
        [Test]
        public void NoneHoldsNothing()
        {
            var none = InputFrame.None;

            Assert.That(none.Move, Is.EqualTo(Vector2.Zero));
            Assert.That(none.Focus, Is.False);
            Assert.That(none.Shot, Is.False);
            Assert.That(none.Bomb, Is.False);
        }

        [Test]
        public void ALongMoveIsCutToLengthOne()
        {
            var input = new InputFrame(new Vector2(1f, 1f), false, false, false);

            Assert.That(input.Move.Length(), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(input.Move.X, Is.EqualTo(input.Move.Y).Within(1e-6f));
        }

        [Test]
        public void AShortMoveIsKept()
        {
            Assert.That(new InputFrame(new Vector2(0.5f, 0f), false, false, false).Move, Is.EqualTo(new Vector2(0.5f, 0f)));
        }

        [Test]
        public void ABrokenMoveIsNoMove()
        {
            Assert.That(new InputFrame(new Vector2(float.NaN, 0f), false, false, false).Move, Is.EqualTo(Vector2.Zero));
            Assert.That(new InputFrame(new Vector2(float.PositiveInfinity, 0f), false, false, false).Move, Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void TheButtonsAreKept()
        {
            var input = new InputFrame(Vector2.Zero, true, true, true);

            Assert.That(input.Focus, Is.True);
            Assert.That(input.Shot, Is.True);
            Assert.That(input.Bomb, Is.True);
        }

        [Test]
        public void TheBombIsThePressBit()
        {
            Assert.That(new InputFrame(Vector2.Zero, false, false, true).Presses, Is.EqualTo(InputFrame.BombPress));
            Assert.That(new InputFrame(Vector2.Zero, true, true, false).Presses, Is.Zero);
        }

        [Test]
        public void WithPressesReplacesOnlyTheBomb()
        {
            var held = new InputFrame(new Vector2(0.5f, 0f), true, true, false);

            var bombed = held.WithPresses(InputFrame.BombPress);
            var cleared = bombed.WithPresses(0);

            Assert.That(bombed.Bomb, Is.True);
            Assert.That(bombed.Move, Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(bombed.Focus, Is.True);
            Assert.That(bombed.Shot, Is.True);
            Assert.That(cleared.Bomb, Is.False);
            Assert.That(cleared.Shot, Is.True);
        }

        [Test]
        public void WithPressesKeepsACutMoveToTheBit()
        {
            var diagonal = new InputFrame(new Vector2(1f, 1f), false, false, false);

            var bombed = diagonal.WithPresses(InputFrame.BombPress);

            Assert.That(System.BitConverter.SingleToInt32Bits(bombed.Move.X), Is.EqualTo(System.BitConverter.SingleToInt32Bits(diagonal.Move.X)));
            Assert.That(System.BitConverter.SingleToInt32Bits(bombed.Move.Y), Is.EqualTo(System.BitConverter.SingleToInt32Bits(diagonal.Move.Y)));
        }
    }
}

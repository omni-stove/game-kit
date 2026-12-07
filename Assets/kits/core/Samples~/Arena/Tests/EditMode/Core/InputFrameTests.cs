using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    public sealed class InputFrameTests
    {
        [Test]
        public void NoneHoldsNoInput()
        {
            var input = InputFrame.None;

            Assert.That(input.Move, Is.EqualTo(Vector2.Zero));
            Assert.That(input.Jump, Is.False);
            Assert.That(input.Dash, Is.False);
            Assert.That(input.Fire, Is.EqualTo(0));
            Assert.That(input.FiresAny, Is.False);
        }

        [Test]
        public void EveryButtonIsKeptApart()
        {
            var input = new InputFrame(new Vector2(0.5f, 0f), jump: true, dash: false, fire: InputFrame.FireBit(0) | InputFrame.FireBit(2));

            Assert.That(input.Move, Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(input.Jump, Is.True);
            Assert.That(input.Dash, Is.False);
            Assert.That(input.Fires(0), Is.True);
            Assert.That(input.Fires(1), Is.False);
            Assert.That(input.Fires(2), Is.True);
            Assert.That(input.Fires(-1), Is.False, "no fire button comes before the first firing slot");
            Assert.That(input.Fires(InputFrame.MaxFireSlots), Is.False);
            Assert.That(input.FiresAny, Is.True);
        }

        [Test]
        public void TheFireButtonsAreTheFiringSlotsInOrder()
        {
            Assert.That(InputFrame.FireBit(0), Is.EqualTo(1));
            Assert.That(InputFrame.FireBit(1), Is.EqualTo(2));
            Assert.That(InputFrame.FireBit(InputFrame.MaxFireSlots - 1), Is.EqualTo(1 << (InputFrame.MaxFireSlots - 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => InputFrame.FireBit(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => InputFrame.FireBit(InputFrame.MaxFireSlots));
        }

        [Test]
        public void BitsAboveTheLastFireButtonAreDropped()
        {
            var input = new InputFrame(Vector2.Zero, false, false, -1);

            Assert.That(input.Fire, Is.EqualTo(InputFrame.AllFire));
        }

        [Test]
        public void AMoveLongerThanOneIsCutToOne()
        {
            var input = new InputFrame(new Vector2(3f, 4f), false, false);

            Assert.That(input.Move.X, Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(input.Move.Y, Is.EqualTo(0.8f).Within(1e-6f));
        }

        [Test]
        public void AMoveThatIsNotANumberStandsStill()
        {
            var input = new InputFrame(new Vector2(float.NaN, 1f), false, false);

            Assert.That(input.Move, Is.EqualTo(Vector2.Zero));
        }
    }
}

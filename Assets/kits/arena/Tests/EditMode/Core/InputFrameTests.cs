using System.Numerics;
using NUnit.Framework;

namespace Arena.Core.Tests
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
            Assert.That(input.FireGun, Is.False);
            Assert.That(input.FireBomb, Is.False);
            Assert.That(input.FirePod, Is.False);
        }

        [Test]
        public void EveryButtonIsKeptApart()
        {
            var input = new InputFrame(new Vector2(0.5f, 0f), jump: true, dash: false, fireGun: true, fireBomb: false, firePod: true);

            Assert.That(input.Move, Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(input.Jump, Is.True);
            Assert.That(input.Dash, Is.False);
            Assert.That(input.Fires(PartSlot.Gun), Is.True);
            Assert.That(input.Fires(PartSlot.Bomb), Is.False);
            Assert.That(input.Fires(PartSlot.Pod), Is.True);
            Assert.That(input.Fires(PartSlot.Frame), Is.False, "a frame does not shoot");
            Assert.That(input.Fires(PartSlot.Legs), Is.False, "legs do not shoot");
        }

        [Test]
        public void AMoveLongerThanOneIsCutToOne()
        {
            var input = new InputFrame(new Vector2(3f, 4f), false, false, false, false, false);

            Assert.That(input.Move.X, Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(input.Move.Y, Is.EqualTo(0.8f).Within(1e-6f));
        }

        [Test]
        public void AMoveThatIsNotANumberStandsStill()
        {
            var input = new InputFrame(new Vector2(float.NaN, 1f), false, false, false, false, false);

            Assert.That(input.Move, Is.EqualTo(Vector2.Zero));
        }
    }
}

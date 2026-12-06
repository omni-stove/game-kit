using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class InputFrameTests
    {
        [Test]
        public void NoneHasNothingPressed()
        {
            var input = InputFrame.None;

            Assert.That(input.Horizontal, Is.Zero);
            Assert.That(input.JumpPressed, Is.False);
            Assert.That(input.JumpHeld, Is.False);
            Assert.That(input.Dash, Is.False);
            Assert.That(input.Attack, Is.False);
        }

        [Test]
        public void AttackIsAPressThatHeldOnlyDrops()
        {
            var input = new InputFrame(0f, false, false, false, true);

            Assert.That(input.Attack, Is.True);
            Assert.That(input.HeldOnly().Attack, Is.False);
            Assert.That(new InputFrame(0f, false, false, false).Attack, Is.False);
        }

        [TestCase(2f, 1f)]
        [TestCase(-3f, -1f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 1f)]
        public void HorizontalIsKeptBetweenMinusOneAndOne(float given, float expected)
        {
            Assert.That(new InputFrame(given, false, false, false).Horizontal, Is.EqualTo(expected));
        }

        [Test]
        public void PressingJumpAlsoCountsAsHoldingIt()
        {
            var input = new InputFrame(0f, true, false, false);

            Assert.That(input.JumpPressed, Is.True);
            Assert.That(input.JumpHeld, Is.True);
        }

        [Test]
        public void HeldOnlyDropsThePressesAndKeepsWhatIsHeld()
        {
            var input = new InputFrame(-0.5f, true, true, true).HeldOnly();

            Assert.That(input.Horizontal, Is.EqualTo(-0.5f));
            Assert.That(input.JumpPressed, Is.False);
            Assert.That(input.JumpHeld, Is.True);
            Assert.That(input.Dash, Is.False);
        }
    }
}

using GameKit.Core;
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
        public void AttackIsAPressThatAStepWithoutPressesDrops()
        {
            var input = new InputFrame(0f, false, false, false, true);

            Assert.That(input.Attack, Is.True);
            Assert.That(input.WithPresses(0).Attack, Is.False);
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
        public void AStepWithoutPressesDropsThePressesAndKeepsWhatIsHeld()
        {
            var input = new InputFrame(-0.5f, true, true, true, true).WithPresses(0);

            Assert.That(input.Horizontal, Is.EqualTo(-0.5f));
            Assert.That(input.JumpPressed, Is.False);
            Assert.That(input.JumpHeld, Is.True);
            Assert.That(input.Dash, Is.False);
            Assert.That(input.Attack, Is.False);
        }

        [Test]
        public void EachPressHasItsOwnBit()
        {
            Assert.That(new InputFrame(0f, true, true, false).Presses, Is.EqualTo(InputFrame.JumpPress));
            Assert.That(new InputFrame(0f, false, false, true).Presses, Is.EqualTo(InputFrame.DashPress));
            Assert.That(new InputFrame(0f, false, false, false, true).Presses, Is.EqualTo(InputFrame.AttackPress));
            Assert.That(new InputFrame(0f, false, true, false).Presses, Is.EqualTo(0), "holding the jump is not a press");
        }

        [Test]
        public void APressOnAFrameWithNoStepIsKeptUntilAStepUsesIt()
        {
            var latch = new ButtonLatch();
            latch.Add(new InputFrame(0f, true, true, true, true).Presses);
            var now = new InputFrame(1f, false, false, false);
            latch.Add(now.Presses);

            var stepped = now.WithPresses(latch.TakePresses());
            var next = now.WithPresses(latch.TakePresses());

            Assert.That(stepped.JumpPressed && stepped.Dash && stepped.Attack, Is.True, "a press on a frame with no step is carried to the next step");
            Assert.That(stepped.JumpHeld, Is.True, "a carried press holds the jump for its step");
            Assert.That(stepped.Horizontal, Is.EqualTo(1f), "the stick is read as it is now");
            Assert.That(next.JumpPressed || next.Dash || next.Attack, Is.False, "a second step in the same frame does not use the press again");
            Assert.That(next.JumpHeld, Is.False);
        }
    }
}

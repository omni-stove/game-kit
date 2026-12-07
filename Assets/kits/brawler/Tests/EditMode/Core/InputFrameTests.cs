using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class InputFrameTests
    {
        [Test]
        public void APressIsKeptUntilAStepUsesIt()
        {
            var latch = new ButtonLatch();
            latch.Add(new InputFrame(1f, 0f, attack: true).Presses);
            var now = new InputFrame(-1f, 0.5f, run: true);
            latch.Add(now.Presses);

            var stepped = now.WithPresses(latch.TakePresses());

            Assert.That(stepped.Attack, Is.True, "a press on a frame with no step is carried to the next step");
            Assert.That(stepped.MoveX, Is.EqualTo(-1f), "the stick is read as it is now");
            Assert.That(stepped.MoveZ, Is.EqualTo(0.5f));
            Assert.That(stepped.Run, Is.True, "running is held, so it is read as it is now");
        }

        [Test]
        public void EveryButtonIsCarried()
        {
            var latch = new ButtonLatch();
            latch.Add(new InputFrame(0f, 0f, jump: true).Presses);
            latch.Add(new InputFrame(0f, 0f, grab: true).Presses);
            latch.Add(new InputFrame(0f, 0f, special: true).Presses);
            latch.Add(new InputFrame(0f, 0f, attack: true).Presses);
            latch.Add(InputFrame.None.Presses);

            var all = InputFrame.None.WithPresses(latch.TakePresses());

            Assert.That(all.Jump && all.Grab && all.Special && all.Attack, Is.True);
            Assert.That(all.Run, Is.False);
        }

        [Test]
        public void AUsedPressIsGoneButTheStickStays()
        {
            var latch = new ButtonLatch();
            var now = new InputFrame(0.5f, -1f, run: true, jump: true, attack: true, grab: true, special: true);
            latch.Add(now.Presses);
            now.WithPresses(latch.TakePresses());

            var used = now.WithPresses(latch.TakePresses());

            Assert.That(used.Jump || used.Attack || used.Grab || used.Special, Is.False, "a second step in the same frame does not use the press again");
            Assert.That(used.MoveX, Is.EqualTo(0.5f));
            Assert.That(used.MoveZ, Is.EqualTo(-1f));
            Assert.That(used.Run, Is.True);
        }

        [Test]
        public void RunningIsNotAPress()
        {
            Assert.That(new InputFrame(0f, 0f, run: true).Presses, Is.EqualTo(0));
        }

        [Test]
        public void EachButtonHasItsOwnBit()
        {
            Assert.That(new InputFrame(0f, 0f, jump: true).Presses, Is.EqualTo(InputFrame.JumpPress));
            Assert.That(new InputFrame(0f, 0f, attack: true).Presses, Is.EqualTo(InputFrame.AttackPress));
            Assert.That(new InputFrame(0f, 0f, grab: true).Presses, Is.EqualTo(InputFrame.GrabPress));
            Assert.That(new InputFrame(0f, 0f, special: true).Presses, Is.EqualTo(InputFrame.SpecialPress));
        }
    }
}

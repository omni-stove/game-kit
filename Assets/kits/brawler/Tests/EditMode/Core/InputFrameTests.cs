using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class InputFrameTests
    {
        [Test]
        public void APressIsKeptUntilAStepUsesIt()
        {
            var pressed = InputFrame.None.Latch(new InputFrame(1f, 0f, attack: true));

            var later = pressed.Latch(new InputFrame(-1f, 0.5f, run: true));

            Assert.That(later.Attack, Is.True, "a press on a frame with no step is carried to the next step");
            Assert.That(later.MoveX, Is.EqualTo(-1f), "the stick is read as it is now");
            Assert.That(later.MoveZ, Is.EqualTo(0.5f));
            Assert.That(later.Run, Is.True, "running is held, so it is read as it is now");
        }

        [Test]
        public void EveryButtonIsCarried()
        {
            var all = InputFrame.None
                .Latch(new InputFrame(0f, 0f, jump: true))
                .Latch(new InputFrame(0f, 0f, grab: true))
                .Latch(new InputFrame(0f, 0f, special: true))
                .Latch(new InputFrame(0f, 0f, attack: true))
                .Latch(InputFrame.None);

            Assert.That(all.Jump && all.Grab && all.Special && all.Attack, Is.True);
            Assert.That(all.Run, Is.False);
        }

        [Test]
        public void AUsedPressIsGoneButTheStickStays()
        {
            var used = new InputFrame(0.5f, -1f, run: true, jump: true, attack: true, grab: true, special: true).Consumed();

            Assert.That(used.Jump || used.Attack || used.Grab || used.Special, Is.False);
            Assert.That(used.MoveX, Is.EqualTo(0.5f));
            Assert.That(used.MoveZ, Is.EqualTo(-1f));
            Assert.That(used.Run, Is.True);
        }
    }
}

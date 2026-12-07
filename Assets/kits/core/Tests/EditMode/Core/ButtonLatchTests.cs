using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ButtonLatchTests
    {
        private const int _jump = 1;
        private const int _attack = 2;
        private const int _grab = 4;

        [Test]
        public void ANewLatchHoldsNothing()
        {
            var latch = new ButtonLatch();

            Assert.That(latch.Latest, Is.EqualTo(0));
            Assert.That(latch.Take(), Is.EqualTo(0));
            Assert.That(latch.TakePresses(), Is.EqualTo(0));
        }

        [Test]
        public void APressLetGoBeforeTheTakeIsKept()
        {
            var latch = new ButtonLatch();
            latch.Add(_jump);
            latch.Add(0);

            Assert.That(latch.Latest, Is.EqualTo(0));
            Assert.That(latch.Take(), Is.EqualTo(_jump));
        }

        [Test]
        public void EveryButtonPressedBeforeTheTakeIsKept()
        {
            var latch = new ButtonLatch();
            latch.Add(_jump);
            latch.Add(_grab);
            latch.Add(_attack);

            Assert.That(latch.TakePresses(), Is.EqualTo(_jump | _attack | _grab));
        }

        [Test]
        public void TakeKeepsReturningTheButtonsStillHeld()
        {
            var latch = new ButtonLatch();
            latch.Add(_jump);
            latch.Add(_attack);

            Assert.That(latch.Take(), Is.EqualTo(_jump | _attack));
            Assert.That(latch.Take(), Is.EqualTo(_attack), "the jump was let go, the attack is still held");

            latch.Add(0);

            Assert.That(latch.Take(), Is.EqualTo(0));
        }

        [Test]
        public void TakePressesUsesAPressOnlyOnce()
        {
            var latch = new ButtonLatch();
            latch.Add(_attack);

            Assert.That(latch.TakePresses(), Is.EqualTo(_attack));
            Assert.That(latch.TakePresses(), Is.EqualTo(0), "a second step in the same frame does not attack again");

            latch.Add(_attack);

            Assert.That(latch.TakePresses(), Is.EqualTo(_attack), "a new press is taken again");
        }

        [Test]
        public void ClearForgetsEverything()
        {
            var latch = new ButtonLatch();
            latch.Add(_jump | _grab);

            latch.Clear();

            Assert.That(latch.Latest, Is.EqualTo(0));
            Assert.That(latch.Take(), Is.EqualTo(0));
            Assert.That(latch.TakePresses(), Is.EqualTo(0));
        }
    }
}

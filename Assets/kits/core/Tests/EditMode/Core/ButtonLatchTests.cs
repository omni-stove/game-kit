using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ButtonLatchTests
    {
        private const int Jump = 1;
        private const int Attack = 2;
        private const int Grab = 4;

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
            latch.Add(Jump);
            latch.Add(0);

            Assert.That(latch.Latest, Is.EqualTo(0));
            Assert.That(latch.Take(), Is.EqualTo(Jump));
        }

        [Test]
        public void EveryButtonPressedBeforeTheTakeIsKept()
        {
            var latch = new ButtonLatch();
            latch.Add(Jump);
            latch.Add(Grab);
            latch.Add(Attack);

            Assert.That(latch.TakePresses(), Is.EqualTo(Jump | Attack | Grab));
        }

        [Test]
        public void TakeKeepsReturningTheButtonsStillHeld()
        {
            var latch = new ButtonLatch();
            latch.Add(Jump);
            latch.Add(Attack);

            Assert.That(latch.Take(), Is.EqualTo(Jump | Attack));
            Assert.That(latch.Take(), Is.EqualTo(Attack), "the jump was let go, the attack is still held");

            latch.Add(0);

            Assert.That(latch.Take(), Is.EqualTo(0));
        }

        [Test]
        public void TakePressesUsesAPressOnlyOnce()
        {
            var latch = new ButtonLatch();
            latch.Add(Attack);

            Assert.That(latch.TakePresses(), Is.EqualTo(Attack));
            Assert.That(latch.TakePresses(), Is.EqualTo(0), "a second step in the same frame does not attack again");

            latch.Add(Attack);

            Assert.That(latch.TakePresses(), Is.EqualTo(Attack), "a new press is taken again");
        }

        [Test]
        public void ClearForgetsEverything()
        {
            var latch = new ButtonLatch();
            latch.Add(Jump | Grab);

            latch.Clear();

            Assert.That(latch.Latest, Is.EqualTo(0));
            Assert.That(latch.Take(), Is.EqualTo(0));
            Assert.That(latch.TakePresses(), Is.EqualTo(0));
        }
    }
}

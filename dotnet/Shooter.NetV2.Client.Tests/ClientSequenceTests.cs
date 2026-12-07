using NUnit.Framework;

namespace Shooter.NetV2.Tests
{
    public sealed class ClientSequenceTests
    {
        [Test]
        public void TheNextNumberIsOneMore()
        {
            Assert.That(ClientSequence.Next(0), Is.EqualTo(1));
            Assert.That(ClientSequence.Next(41), Is.EqualTo(42));
        }

        [Test]
        public void TheLastNumberDoesNotGoRoundToZeroOrBelow()
        {
            Assert.That(ClientSequence.Next(int.MaxValue - 1), Is.EqualTo(int.MaxValue));
            Assert.That(ClientSequence.Next(int.MaxValue), Is.EqualTo(int.MaxValue), "the server drops a number at or below the last one it took");
        }
    }
}

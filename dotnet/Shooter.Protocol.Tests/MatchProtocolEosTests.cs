using GameKit.Net;
using NUnit.Framework;

namespace Shooter.Protocol.Tests
{
    public sealed class MatchProtocolEosTests
    {
        [Test]
        public void TheShooterKeepsItsOwnSocketNameOnEos()
        {
            var options = MatchProtocol.EosOptions();

            Assert.That(options.SocketName, Is.EqualTo("shooter"));
            Assert.That(options.SocketName, Is.Not.EqualTo(EosTransportOptions.DefaultSocketName));
        }

        [Test]
        public void EachCallGivesFreshOptions()
        {
            var first = MatchProtocol.EosOptions();
            first.SocketName = "other";

            Assert.That(MatchProtocol.EosOptions().SocketName, Is.EqualTo("shooter"));
        }
    }
}

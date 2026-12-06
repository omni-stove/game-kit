using System;
using Arena.Core.Net;
using NUnit.Framework;

namespace Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class NetRequestTests
    {
        private static readonly string[] _noOnlineArguments = { "Arena", "-batchmode" };

        [Test]
        public void NoOnlineArgumentMeansNoRequest()
        {
            Assert.That(NetRequest.FromArgs(_noOnlineArguments, 7790), Is.Null);
        }

        [Test]
        public void HostOpensTheDefaultPortUnlessAPortIsGiven()
        {
            var plain = NetRequest.FromArgs(new[] { NetRequest.HostArgument }, 7790);
            var ported = NetRequest.FromArgs(new[] { NetRequest.PortArgument, "8000", NetRequest.HostArgument }, 7790);

            Assert.That(plain.Role, Is.EqualTo(NetRole.Host));
            Assert.That(plain.Port, Is.EqualTo((ushort)7790));
            Assert.That(plain.Address, Is.Empty);
            Assert.That(ported.Port, Is.EqualTo((ushort)8000));
        }

        [Test]
        public void JoinTakesTheAddressOfTheHost()
        {
            var request = NetRequest.FromArgs(new[] { NetRequest.JoinArgument, "127.0.0.1", NetRequest.PortArgument, "8001" }, 7790);

            Assert.That(request.Role, Is.EqualTo(NetRole.Guest));
            Assert.That(request.Address, Is.EqualTo("127.0.0.1"));
            Assert.That(request.Port, Is.EqualTo((ushort)8001));
        }

        [Test]
        public void UnreadableArgumentsAreRejected()
        {
            var cases = new[]
            {
                new[] { NetRequest.JoinArgument },
                new[] { NetRequest.JoinArgument, NetRequest.HostArgument },
                new[] { NetRequest.HostArgument, NetRequest.JoinArgument, "127.0.0.1" },
                new[] { NetRequest.HostArgument, NetRequest.PortArgument, "0" },
                new[] { NetRequest.HostArgument, NetRequest.PortArgument, "70000" },
                new[] { NetRequest.HostArgument, NetRequest.PortArgument, "port" },
            };

            foreach (var args in cases)
            {
                Assert.Throws<ArgumentException>(() => NetRequest.FromArgs(args, 7790), string.Join(" ", args));
            }
        }
    }
}

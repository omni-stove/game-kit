using System;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class NetRequestTests
    {
        private const ushort _configuredPort = 7790;

        private static readonly string[] _noOnlineArguments = { "Arena", "-batchmode" };

        private static NetRequest Read(params string[] args)
        {
            return NetRequest.FromArgs(args, _configuredPort);
        }

        [Test]
        public void NoModeMeansNoRequest()
        {
            Assert.That(Read(_noOnlineArguments), Is.Null);
            Assert.That(Read(NetLaunchOptions.PortFlag, "8000"), Is.Null, "a port alone does not open a room");
        }

        [Test]
        public void AServerOpensTheConfiguredPortOnEveryAddressUnlessToldOtherwise()
        {
            var plain = Read("Arena", NetLaunchOptions.ModeFlag, "server");
            var ported = Read(NetLaunchOptions.PortFlag, "8000", NetLaunchOptions.ModeFlag, "server");
            var bound = Read(NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.AddressFlag, "192.168.0.4");

            Assert.That(plain.Role, Is.EqualTo(NetRole.Host));
            Assert.That(plain.Port, Is.EqualTo(_configuredPort), "the port comes from the configured value, not the core default");
            Assert.That(plain.Port, Is.Not.EqualTo(NetLaunchOptions.DefaultPort));
            Assert.That(plain.Address, Is.Empty);
            Assert.That(ported.Port, Is.EqualTo((ushort)8000));
            Assert.That(bound.Address, Is.EqualTo("192.168.0.4"));
        }

        [Test]
        public void AClientJoinsTheGivenAddress()
        {
            var request = Read(NetLaunchOptions.ModeFlag, "client", NetLaunchOptions.AddressFlag, "192.168.0.4", NetLaunchOptions.PortFlag, "8001");

            Assert.That(request.Role, Is.EqualTo(NetRole.Guest));
            Assert.That(request.Address, Is.EqualTo("192.168.0.4"));
            Assert.That(request.Port, Is.EqualTo((ushort)8001));
        }

        [Test]
        public void AClientWithoutAnAddressJoinsThisMachine()
        {
            var request = Read(NetLaunchOptions.ModeFlag, "client");

            Assert.That(request.Role, Is.EqualTo(NetRole.Guest));
            Assert.That(request.Address, Is.EqualTo(NetLaunchOptions.DefaultAddress));
            Assert.That(request.Port, Is.EqualTo(_configuredPort));
        }

        [Test]
        public void UnityArgumentsAroundTheModeAreIgnored()
        {
            var request = Read("Arena", "-batchmode", "-nographics", NetLaunchOptions.ModeFlag, "server", "-logFile", "-");

            Assert.That(request.Role, Is.EqualTo(NetRole.Host));
        }

        [Test]
        public void UnreadableArgumentsAreRejected()
        {
            var cases = new[]
            {
                new[] { NetLaunchOptions.ModeFlag },
                new[] { NetLaunchOptions.ModeFlag, "host" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.ModeFlag, "client" },
                new[] { NetLaunchOptions.ModeFlag, "client", NetLaunchOptions.AddressFlag, "0.0.0.0" },
                new[] { NetLaunchOptions.ModeFlag, "client", NetLaunchOptions.AddressFlag, "arena.example" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.PortFlag, "0" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.PortFlag, "70000" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.PortFlag, "port" },
            };

            foreach (var args in cases)
            {
                Assert.Throws<ArgumentException>(() => Read(args), string.Join(" ", args));
            }
        }

        [Test]
        public void ArgumentsAnArenaMatchDoesNotUseAreRejected()
        {
            var cases = new[]
            {
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.TransportFlag, "eos" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.MapFlag, "Arena" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.BotsFlag, "2" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.RegisterLobbyFlag, "203.0.113.10:7790" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.NetLatencyFlag, "100" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.DrainTimeoutFlag, "10" },
                new[] { NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.LogFormatFlag, "json" },
            };

            foreach (var args in cases)
            {
                var error = Assert.Throws<ArgumentException>(() => Read(args), string.Join(" ", args));
                Assert.That(error.Message, Does.Contain(args[2]), string.Join(" ", args));
            }
        }

        [Test]
        public void AnExplicitUdpTransportIsAccepted()
        {
            var request = Read(NetLaunchOptions.ModeFlag, "server", NetLaunchOptions.TransportFlag, "udp");

            Assert.That(request.Role, Is.EqualTo(NetRole.Host));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => NetRequest.FromArgs(null, _configuredPort));
        }
    }
}

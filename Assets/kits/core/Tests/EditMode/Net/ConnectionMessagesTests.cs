using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class ConnectionMessagesTests
    {
        private const ushort _protocol = 7;
        private const int _maxReasonBytes = 16;

        [Test]
        public void TheConnectionMessagesUseTheReservedIds()
        {
            Assert.That(new ConnectRequestMessage(_protocol).Id, Is.EqualTo(ConnectionMessageIds.ConnectRequest));
            Assert.That(new ConnectRejectedMessage(_maxReasonBytes).Id, Is.EqualTo(ConnectionMessageIds.ConnectRejected));
            Assert.That(new ServerDisconnectingMessage(_maxReasonBytes).Id, Is.EqualTo(ConnectionMessageIds.ServerDisconnecting));
            Assert.That(new AntiCheatToServerMessage().Id, Is.EqualTo(ConnectionMessageIds.AntiCheatToServer));
            Assert.That(new AntiCheatToClientMessage().Id, Is.EqualTo(ConnectionMessageIds.AntiCheatToClient));
        }

        [Test]
        public void AConnectRequestCarriesTheProtocolVersionItWasMadeWith()
        {
            var table = new MessageTable(new IMessage[] { new ConnectRequestMessage(0) });
            var writer = new MessageWriter();
            writer.WriteMessage(new ConnectRequestMessage(_protocol) { ClientVersion = "1.2.3", RejoinKey = "k", DisplayName = "Ace" });

            var got = (ConnectRequestMessage)table.Read(writer.AsSegment());

            Assert.That(got.ProtocolVersion, Is.EqualTo(_protocol));
            Assert.That(got.ClientVersion, Is.EqualTo("1.2.3"));
            Assert.That(got.RejoinKey, Is.EqualTo("k"));
            Assert.That(got.DisplayName, Is.EqualTo("Ace"));
            Assert.That(got.HasExtras, Is.False);
        }

        [Test]
        public void AConnectRequestTakesAsManyNameBytesAsADisplayName()
        {
            Assert.That(ConnectRequestMessage.MaxDisplayNameBytes, Is.EqualTo(PlayerDisplayName.MaxBytes));
            Assert.That(ConnectRequestMessage.MaxDisplayNameBytes, Is.EqualTo(64));
        }

        [Test]
        public void AReasonWithinTheLimitRoundTrips()
        {
            var table = new MessageTable(new IMessage[] { new ConnectRejectedMessage(_maxReasonBytes), new ServerDisconnectingMessage(_maxReasonBytes) });
            var writer = new MessageWriter();
            writer.WriteMessage(new ConnectRejectedMessage(_maxReasonBytes) { Reason = new string('r', _maxReasonBytes) });
            var rejected = (ConnectRejectedMessage)table.Read(writer.AsSegment());
            writer.Reset();
            writer.WriteMessage(new ServerDisconnectingMessage(_maxReasonBytes) { Reason = "stopping" });
            var disconnecting = (ServerDisconnectingMessage)table.Read(writer.AsSegment());

            Assert.That(rejected.Reason, Is.EqualTo(new string('r', _maxReasonBytes)));
            Assert.That(disconnecting.Reason, Is.EqualTo("stopping"));
        }

        [Test]
        public void AReasonOverTheLimitIsNotWritten()
        {
            var writer = new MessageWriter();

            Assert.Throws<ArgumentException>(
                () => writer.WriteMessage(new ConnectRejectedMessage(_maxReasonBytes) { Reason = new string('r', _maxReasonBytes + 1) }));
            Assert.Throws<ArgumentException>(
                () => writer.WriteMessage(new ServerDisconnectingMessage(_maxReasonBytes) { Reason = new string('r', _maxReasonBytes + 1) }));
        }

        [Test]
        public void AReasonOverTheReadersLimitIsUnreadable()
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new ConnectRejectedMessage(_maxReasonBytes + 1) { Reason = new string('r', _maxReasonBytes + 1) });
            var table = new MessageTable(new IMessage[] { new ConnectRejectedMessage(_maxReasonBytes) });

            Assert.Throws<MessageReadException>(() => table.Read(writer.AsSegment()));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(MessageWriter.MaxStringBytes + 1)]
        public void AReasonLimitOutsideAStringIsRefused(int maxReasonBytes)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConnectRejectedMessage(maxReasonBytes));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ServerDisconnectingMessage(maxReasonBytes));
        }

        [Test]
        public void AnAntiCheatPacketRoundTripsInItsDirectionOnly()
        {
            var toServer = new MessageTable(new IMessage[] { new AntiCheatToServerMessage() });
            var sent = new AntiCheatToClientMessage();
            sent.SetPacket(new ArraySegment<byte>(new byte[] { 1, 2, 3 }));
            var writer = new MessageWriter();
            writer.WriteMessage(sent);

            Assert.Throws<MessageReadException>(() => toServer.Read(writer.AsSegment()));

            var toClient = new MessageTable(new IMessage[] { new AntiCheatToClientMessage() });
            var got = (AntiCheatToClientMessage)toClient.Read(writer.AsSegment());
            Assert.That(got.Packet.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }
    }
}

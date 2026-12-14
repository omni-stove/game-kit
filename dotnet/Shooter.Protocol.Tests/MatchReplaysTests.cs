using System;
using System.IO;
using GameKit.Core;
using GameKit.Net;
using NUnit.Framework;

namespace Shooter.Protocol.Tests
{
    public sealed class MatchReplaysTests
    {
        [Test]
        public void TheAcceptanceReaderTakesTheMapTickRateAndPlayerFromTheAcceptance()
        {
            var read = MatchReplays.AcceptanceReader();

            Assert.That(read(Accepted("Harbor", 30, 4), out var acceptance), Is.True);
            Assert.That(acceptance.Map, Is.EqualTo("Harbor"));
            Assert.That(acceptance.TickRate, Is.EqualTo(30));
            Assert.That(acceptance.PlayerId, Is.EqualTo(4));
        }

        [Test]
        public void TheAcceptanceReaderPassesOverOtherMessages()
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new ConnectRejectedMessage(MatchProtocol.MaxReasonBytes) { Reason = "full" });

            Assert.That(MatchReplays.AcceptanceReader()(writer.AsSegment(), out _), Is.False);
        }

        [Test]
        public void ACutOffAcceptanceIsUnreadable()
        {
            var whole = Accepted("Harbor", 30, 4);
            var read = MatchReplays.AcceptanceReader();

            Assert.Throws<MessageReadException>(() => read(new ArraySegment<byte>(whole.Array, whole.Offset, whole.Count - 1), out _));
        }

        [Test]
        public void APlaybackReadsTheShooterProtocolVersion()
        {
            var file = new MemoryStream();
            using (var writer = new ReplayWriter(
                file, new ReplayHeader(MatchProtocol.Version, "0.2.0", "Harbor", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), 30, 1), true))
            {
                writer.Finish(0);
            }

            file.Position = 0;
            var replay = MatchReplays.OpenPlayback(file, _ => { });
            Assert.That(replay.Header.ProtocolVersion, Is.EqualTo(MatchProtocol.Version));

            var recorder = MatchReplays.CreateRecorder(replay, new MemoryStream(), "0.2.0", _ => { });
            recorder.Dispose();
            Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Abandoned), "nothing was accepted, so nothing is kept");
        }

        private static ArraySegment<byte> Accepted(string map, int tickRate, int playerId)
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new ConnectAcceptedMessage { PlayerId = playerId, ServerVersion = "1", TickRate = tickRate, Map = map, MaxHealth = 100 });
            return new ArraySegment<byte>(writer.ToArray());
        }
    }
}

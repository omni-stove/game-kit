using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    // 承認の形はゲームごとに違うので、ここでは TestMessage の値を tick の速さとして読む承認で確かめる。
    public sealed class ReplayRecorderTests
    {
        private const ushort _protocol = 31;
        private const int _tickRate = 10;
        private const int _playerId = 3;
        private const string _map = "Arena";
        private const string _clientVersion = "0.2.0";

        private static readonly DateTime _recordedAt = new DateTime(2026, 11, 18, 12, 30, 0, DateTimeKind.Utc);
        private static readonly ConnectionId _server = new ConnectionId(7);

        private readonly List<string> _logs = new List<string>();
        private QueueTransport _inner;
        private double _now;
        private int _acceptanceReads;

        [SetUp]
        public void SetUp()
        {
            _logs.Clear();
            _inner = new QueueTransport();
            _now = 0d;
            _acceptanceReads = 0;
        }

        [TearDown]
        public void TearDown()
        {
            _inner.Dispose();
        }

        [Test]
        public void TheHeaderTakesTheProtocolVersionAndTheAcceptanceItWasGiven()
        {
            var output = new MemoryStream();
            using (var recorder = NewRecorder(output))
            {
                recorder.Connect("server", 7777);
                Receive(recorder, 0.0, TransportEvent.Connected(_server));
                Receive(recorder, 0.15, Data(Accepted()));

                Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Recording));
                Assert.That(recorder.Header.ProtocolVersion, Is.EqualTo(_protocol));
                Assert.That(recorder.Header.ClientVersion, Is.EqualTo(_clientVersion));
                Assert.That(recorder.Header.MapId, Is.EqualTo(_map));
                Assert.That(recorder.Header.TickRate, Is.EqualTo(_tickRate));
                Assert.That(recorder.Header.PlayerId, Is.EqualTo(_playerId));
                Assert.That(recorder.Header.RecordedAtUtc, Is.EqualTo(_recordedAt));
                Assert.That(recorder.RecordedEvents, Is.EqualTo(2), "the connect waited for the acceptance and is written with it");
            }
        }

        [Test]
        public void RecordedEventsPlayBackInOrderAtTheirTick()
        {
            var file = RecordMatch();

            var played = new List<(int Tick, TransportEventKind Kind, string Reason)>();
            using (var replay = new ReplayTransport(new MemoryStream(file), _protocol, _logs.Add))
            {
                Assert.That(replay.Header.MapId, Is.EqualTo(_map));
                replay.Connect("ignored", 0);
                for (var tick = 0; tick <= 25 && replay.IsActive; tick++)
                {
                    while (replay.TryReceive(out var e))
                    {
                        played.Add((tick, e.Kind, e.Kind == TransportEventKind.Disconnected ? e.Reason : ""));
                    }

                    replay.Advance(1f / _tickRate);
                }

                Assert.That(replay.IsEnded, Is.True);
            }

            Assert.That(played, Is.EqualTo(new[]
            {
                (0, TransportEventKind.Connected, ""),
                (1, TransportEventKind.Data, ""),
                (5, TransportEventKind.Data, ""),
                (20, TransportEventKind.Disconnected, "server closed"),
            }));
        }

        [Test]
        public void AReplayOfAnotherProtocolIsRefused()
        {
            var file = RecordMatch();

            var error = Assert.Throws<InvalidDataException>(() => new ReplayTransport(new MemoryStream(file), _protocol + 1, _logs.Add));

            Assert.That(error.Message, Does.Contain("protocol " + _protocol));
            Assert.That(error.Message, Does.Contain("reads protocol " + (_protocol + 1)));
        }

        [Test]
        public void OtherMessagesDoNotStartTheRecording()
        {
            using (var recorder = NewRecorder(new MemoryStream()))
            {
                recorder.Connect("server", 7777);
                Receive(recorder, 0.1, Data(Message(ConnectionMessageIds.ConnectRejected, 1)));

                Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Waiting));
                Assert.That(recorder.HasRecording, Is.False);
                Assert.That(_acceptanceReads, Is.EqualTo(1), "every message before the acceptance is offered to the reader");
            }
        }

        [Test]
        public void AnUnreadableAcceptanceDoesNotStartTheRecording()
        {
            var output = new MemoryStream();
            var recorder = new ReplayRecorder(
                _inner, output, _protocol, Unreadable, _clientVersion, _logs.Add, () => _now, () => _recordedAt);
            recorder.Connect("server", 7777);
            Receive(recorder, 0.1, Data(Accepted()));

            Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Waiting));

            Receive(recorder, 0.2, TransportEvent.Disconnected(_server, "bye"));
            Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Abandoned));
            Assert.That(recorder.HasRecording, Is.False);
            Assert.That(output.CanWrite, Is.False, "an abandoned recording closes its file");
        }

        [Test]
        public void AnAcceptanceTheHeaderCannotHoldAbandonsTheRecording()
        {
            var output = new MemoryStream();
            var recorder = new ReplayRecorder(
                _inner, output, _protocol, NoTickRate, _clientVersion, _logs.Add, () => _now, () => _recordedAt);
            recorder.Connect("server", 7777);
            Receive(recorder, 0.1, Data(Accepted()));

            Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Abandoned));
            Assert.That(recorder.HasRecording, Is.False);
        }

        [Test]
        public void MissingPartsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ReplayRecorder(_inner, new MemoryStream(), _protocol, null, _clientVersion, _logs.Add));
            Assert.Throws<ArgumentNullException>(
                () => new ReplayRecorder(null, new MemoryStream(), _protocol, ReadAcceptance, _clientVersion, _logs.Add));
            Assert.Throws<ArgumentNullException>(
                () => new ReplayTransport(new MemoryStream(), _protocol, null));
            Assert.Throws<ArgumentNullException>(() => ReplayTransport.CheckProtocol(null, _protocol));
        }

        private byte[] RecordMatch()
        {
            var output = new MemoryStream();
            var recorder = NewRecorder(output);
            recorder.Connect("server", 7777);
            Receive(recorder, 0.0, TransportEvent.Connected(_server));
            Receive(recorder, 0.15, Data(Accepted()));
            Receive(recorder, 0.51, Data(Message(40, 9)));
            Receive(recorder, 2.00, TransportEvent.Disconnected(_server, "server closed"));
            Assert.That(recorder.State, Is.EqualTo(ReplayRecorderState.Finished), "the server's disconnect ends the recording");
            _now = 3.0;
            recorder.Dispose();
            return output.ToArray();
        }

        private ReplayRecorder NewRecorder(Stream output)
        {
            return new ReplayRecorder(_inner, output, _protocol, ReadAcceptance, _clientVersion, _logs.Add, () => _now, () => _recordedAt);
        }

        private bool ReadAcceptance(ArraySegment<byte> payload, out ReplayAcceptance acceptance)
        {
            _acceptanceReads++;
            acceptance = default;
            var reader = new MessageReader(payload);
            if (reader.ReadMessageId() != ConnectionMessageIds.ConnectAccepted)
            {
                return false;
            }

            var message = new TestMessage(ConnectionMessageIds.ConnectAccepted);
            reader.ReadMessageBody(message);
            reader.ExpectEnd();
            acceptance = new ReplayAcceptance(_map, message.Value, _playerId);
            return true;
        }

        private static bool Unreadable(ArraySegment<byte> payload, out ReplayAcceptance acceptance)
        {
            throw new MessageReadException("the acceptance is cut off");
        }

        private static bool NoTickRate(ArraySegment<byte> payload, out ReplayAcceptance acceptance)
        {
            acceptance = new ReplayAcceptance(_map, 0, _playerId);
            return true;
        }

        private void Receive(ReplayRecorder recorder, double seconds, TransportEvent transportEvent)
        {
            _now = seconds;
            _inner.Enqueue(transportEvent);
            Assert.That(recorder.TryReceive(out _), Is.True);
        }

        private static TransportEvent Data(byte[] bytes)
        {
            return TransportEvent.Data(_server, TransportChannel.Reliable, new ArraySegment<byte>(bytes));
        }

        private static byte[] Accepted()
        {
            return Message(ConnectionMessageIds.ConnectAccepted, _tickRate);
        }

        private static byte[] Message(ushort id, int value)
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(id) { Value = value });
            return writer.ToArray();
        }

        private sealed class QueueTransport : IMatchTransport
        {
            private readonly Queue<TransportEvent> _events = new Queue<TransportEvent>();

            public bool IsActive { get; private set; }

            public void Enqueue(TransportEvent transportEvent)
            {
                _events.Enqueue(transportEvent);
            }

            public void Listen(string address, ushort port)
            {
                throw new InvalidOperationException("a client transport does not listen");
            }

            public void Connect(string address, ushort port)
            {
                IsActive = true;
            }

            public void Disconnect(ConnectionId connection, string reason)
            {
            }

            public void Send(ConnectionId connection, TransportChannel channel, ArraySegment<byte> payload)
            {
            }

            public int GetMaxPayloadSize(TransportChannel channel)
            {
                return MessageWriter.DefaultMaxLength;
            }

            public bool TryGetRoundTripTime(ConnectionId connection, out int milliseconds)
            {
                milliseconds = 0;
                return false;
            }

            public bool TryReceive(out TransportEvent transportEvent)
            {
                if (_events.Count == 0)
                {
                    transportEvent = default;
                    return false;
                }

                transportEvent = _events.Dequeue();
                return true;
            }

            public void Shutdown(string reason)
            {
                IsActive = false;
            }

            public void Dispose()
            {
                IsActive = false;
            }
        }
    }
}

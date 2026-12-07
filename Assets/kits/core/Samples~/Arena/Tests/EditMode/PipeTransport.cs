using System;
using System.Collections.Generic;
using GameKit.Net;

namespace GameKit.Samples.Arena.Tests
{
    // UDP を開かずに 1 対 1 をつなぐ通信路。届け方は送った順のまま落とさない。
    internal sealed class PipeTransport : IMatchTransport
    {
        private static readonly ConnectionId _id = new ConnectionId(1);

        private readonly Queue<TransportEvent> _inbox = new Queue<TransportEvent>();
        private PipeTransport _other;
        private bool _listening;

        // Connect でつなぐ先。
        public PipeTransport Target { get; set; }

        public bool FailListen { get; set; }

        public bool IsDisposed { get; private set; }

        public bool IsActive => _listening || _other != null;

        public void Listen(string address, ushort port)
        {
            if (FailListen)
            {
                throw new InvalidOperationException("could not listen on port " + port);
            }

            _listening = true;
        }

        public void Connect(string address, ushort port)
        {
            var server = Target;
            if (server == null || !server._listening || server._other != null)
            {
                _inbox.Enqueue(TransportEvent.Disconnected(_id, string.Empty));
                return;
            }

            _other = server;
            server._other = this;
            server._inbox.Enqueue(TransportEvent.Connected(_id));
            _inbox.Enqueue(TransportEvent.Connected(_id));
        }

        public void Disconnect(ConnectionId connection, string reason)
        {
            var other = _other;
            if (other == null)
            {
                return;
            }

            _other = null;
            other._other = null;
            _inbox.Enqueue(TransportEvent.Disconnected(_id, reason));
            other._inbox.Enqueue(TransportEvent.Disconnected(_id, reason));
        }

        public void Send(ConnectionId connection, TransportChannel channel, ArraySegment<byte> payload)
        {
            if (_other == null)
            {
                return;
            }

            var copy = new byte[payload.Count];
            Buffer.BlockCopy(payload.Array, payload.Offset, copy, 0, payload.Count);
            _other._inbox.Enqueue(TransportEvent.Data(_id, channel, new ArraySegment<byte>(copy)));
        }

        public int GetMaxPayloadSize(TransportChannel channel)
        {
            return channel == TransportChannel.Unreliable ? 1200 : MessageWriter.DefaultMaxLength;
        }

        public bool TryGetRoundTripTime(ConnectionId connection, out int milliseconds)
        {
            milliseconds = 0;
            return false;
        }

        public bool TryReceive(out TransportEvent transportEvent)
        {
            if (_inbox.Count == 0)
            {
                transportEvent = default;
                return false;
            }

            transportEvent = _inbox.Dequeue();
            return true;
        }

        public void Shutdown(string reason)
        {
            Disconnect(_id, reason);
            _listening = false;
        }

        public void Dispose()
        {
            Shutdown(null);
            IsDisposed = true;
        }
    }
}

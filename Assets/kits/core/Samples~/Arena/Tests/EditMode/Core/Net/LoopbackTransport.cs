using System;
using System.Collections.Generic;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Tests.Net
{
    // UDP を開かずに 2 つの側をつなぐ通信路。届け方は送った順のまま、DropUnreliable のときだけ落ちてよいものを捨てる。
    internal sealed class LoopbackTransport : IMatchTransport
    {
        public const int UnreliableMax = 1200;

        private readonly Queue<Item> _inbox = new Queue<Item>();
        private readonly Dictionary<ulong, Link> _links = new Dictionary<ulong, Link>();
        private ulong _lastId;
        private bool _listening;

        // Connect でつなぐ先。
        public LoopbackTransport Target { get; set; }

        public bool DropUnreliable { get; set; }

        public List<TransportChannel> SentChannels { get; } = new List<TransportChannel>();

        public List<string> ReceivedReasons { get; } = new List<string>();

        public string ShutdownReason { get; private set; }

        public bool IsDisposed { get; private set; }

        public bool IsActive => _listening || _links.Count > 0;

        public int ConnectionCount => _links.Count;

        public void Listen(string address, ushort port)
        {
            _listening = true;
        }

        public void Connect(string address, ushort port)
        {
            var server = Target;
            if (server == null || !server._listening)
            {
                Enqueue(Item.Disconnected(Next(), string.Empty));
                return;
            }

            var mine = Next();
            var theirs = server.Next();
            _links.Add(mine.Value, new Link(server, theirs));
            server._links.Add(theirs.Value, new Link(this, mine));
            server.Enqueue(Item.Connected(theirs));
            Enqueue(Item.Connected(mine));
        }

        public void Disconnect(ConnectionId connection, string reason)
        {
            if (!_links.TryGetValue(connection.Value, out var link))
            {
                return;
            }

            _links.Remove(connection.Value);
            link.Other._links.Remove(link.OtherId.Value);
            Enqueue(Item.Disconnected(connection, reason ?? string.Empty));
            link.Other.Enqueue(Item.Disconnected(link.OtherId, reason ?? string.Empty));
        }

        public void Send(ConnectionId connection, TransportChannel channel, ArraySegment<byte> payload)
        {
            if (payload.Count == 0 || payload.Count > GetMaxPayloadSize(channel))
            {
                throw new ArgumentException("payload does not fit the " + channel + " channel", nameof(payload));
            }

            if (!_links.TryGetValue(connection.Value, out var link))
            {
                return;
            }

            SentChannels.Add(channel);
            if (channel == TransportChannel.Unreliable && DropUnreliable)
            {
                return;
            }

            var copy = new byte[payload.Count];
            Buffer.BlockCopy(payload.Array, payload.Offset, copy, 0, payload.Count);
            link.Other.Enqueue(Item.Data(link.OtherId, channel, copy));
        }

        public int GetMaxPayloadSize(TransportChannel channel)
        {
            return channel == TransportChannel.Unreliable ? UnreliableMax : MessageWriter.DefaultMaxLength;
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

            var item = _inbox.Dequeue();
            switch (item.Kind)
            {
                case TransportEventKind.Connected:
                    transportEvent = TransportEvent.Connected(item.Connection);
                    break;
                case TransportEventKind.Disconnected:
                    ReceivedReasons.Add(item.Reason);
                    transportEvent = TransportEvent.Disconnected(item.Connection, item.Reason);
                    break;
                default:
                    transportEvent = TransportEvent.Data(item.Connection, item.Channel, new ArraySegment<byte>(item.Bytes));
                    break;
            }

            return true;
        }

        public void Shutdown(string reason)
        {
            ShutdownReason ??= reason;
            foreach (var id in new List<ulong>(_links.Keys))
            {
                Disconnect(new ConnectionId(id), reason);
            }

            _listening = false;
            _inbox.Clear();
        }

        public void Dispose()
        {
            Shutdown(null);
            IsDisposed = true;
        }

        // テストが相手の側の代わりにメッセージを送る。
        public void SendMessage(IMessage message, TransportChannel channel = TransportChannel.Reliable)
        {
            var writer = new MessageWriter();
            writer.WriteMessage(message);
            SendRaw(writer.ToArray(), channel);
        }

        public void SendRaw(byte[] bytes, TransportChannel channel = TransportChannel.Reliable)
        {
            foreach (var id in _links.Keys)
            {
                Send(new ConnectionId(id), channel, new ArraySegment<byte>(bytes));
                return;
            }

            throw new InvalidOperationException("not connected");
        }

        // テストが受け取ったものを読む。
        public List<TransportEvent> Drain()
        {
            var events = new List<TransportEvent>();
            while (TryReceive(out var e))
            {
                // 中身は次の TryReceive まで保証しないので写す。
                events.Add(e.Kind == TransportEventKind.Data
                    ? TransportEvent.Data(e.Connection, e.Channel, new ArraySegment<byte>(Copy(e.Payload)))
                    : e);
            }

            return events;
        }

        private static byte[] Copy(ArraySegment<byte> payload)
        {
            var copy = new byte[payload.Count];
            Buffer.BlockCopy(payload.Array, payload.Offset, copy, 0, payload.Count);
            return copy;
        }

        private ConnectionId Next()
        {
            _lastId++;
            return new ConnectionId(_lastId);
        }

        private void Enqueue(Item item)
        {
            _inbox.Enqueue(item);
        }

        private sealed class Link
        {
            public Link(LoopbackTransport other, ConnectionId otherId)
            {
                Other = other;
                OtherId = otherId;
            }

            public LoopbackTransport Other { get; }

            public ConnectionId OtherId { get; }
        }

        private readonly struct Item
        {
            private Item(TransportEventKind kind, ConnectionId connection, TransportChannel channel, byte[] bytes, string reason)
            {
                Kind = kind;
                Connection = connection;
                Channel = channel;
                Bytes = bytes;
                Reason = reason;
            }

            public TransportEventKind Kind { get; }

            public ConnectionId Connection { get; }

            public TransportChannel Channel { get; }

            public byte[] Bytes { get; }

            public string Reason { get; }

            public static Item Connected(ConnectionId connection) => new Item(TransportEventKind.Connected, connection, default, null, null);

            public static Item Disconnected(ConnectionId connection, string reason) => new Item(TransportEventKind.Disconnected, connection, default, null, reason);

            public static Item Data(ConnectionId connection, TransportChannel channel, byte[] bytes) => new Item(TransportEventKind.Data, connection, channel, bytes, null);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Net
{
    // 1 つの Id に載せた扱い手は、Id ごとの扱い手と全部の Id を受ける扱い手を混ぜて、載せた順に呼ぶ。
    // 届いた Id ごとの並びを初めて配るときに作って持つのは、毎 tick 届くメッセージで並びを作り直して GC を起こさないため。
    // 扱い手の無い Id を投げずに false で返すのは、知らない Id をどう扱うか (捨てる・切る・別の受け手に回す) が呼ぶ側ごとに違うため。
    public sealed class MessageHandlerTable
    {
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Dictionary<ushort, IMessageHandler[]> _byId = new Dictionary<ushort, IMessageHandler[]>();
        private readonly List<IMessageHandler> _gather = new List<IMessageHandler>();

        public int Count => _entries.Count;

        public void Add(ushort id, IMessageHandler handler)
        {
            AddEntry(id, false, handler);
        }

        public void Add<TMessage>(ushort id, Action<ConnectionId, TMessage> handle)
            where TMessage : class, IMessage
        {
            Add(id, new MessageHandler<TMessage>(handle));
        }

        public void AddForEveryId(IMessageHandler handler)
        {
            AddEntry(0, true, handler);
        }

        public bool Handles(ushort id)
        {
            return HandlersOf(id).Length > 0;
        }

        public bool Dispatch(ConnectionId connection, IMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            var handlers = HandlersOf(message.Id);
            for (var i = 0; i < handlers.Length; i++)
            {
                handlers[i].Handle(connection, message);
            }

            return handlers.Length > 0;
        }

        private void AddEntry(ushort id, bool everyId, IMessageHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            foreach (var existing in _entries)
            {
                if (!ReferenceEquals(existing.Handler, handler))
                {
                    continue;
                }

                // 同じ扱い手が 2 度載ると 1 つのメッセージを 2 度扱うので、組み立ての誤りとして断る
                if (existing.EveryId || everyId || existing.Id == id)
                {
                    throw new ArgumentException(
                        everyId
                            ? "the handler is already in the table"
                            : "the handler is already in the table for message id " + id.ToString(CultureInfo.InvariantCulture),
                        nameof(handler));
                }
            }

            _entries.Add(new Entry(id, everyId, handler));
            _byId.Clear();
        }

        private IMessageHandler[] HandlersOf(ushort id)
        {
            if (_byId.TryGetValue(id, out var handlers))
            {
                return handlers;
            }

            _gather.Clear();
            foreach (var entry in _entries)
            {
                if (entry.EveryId || entry.Id == id)
                {
                    _gather.Add(entry.Handler);
                }
            }

            handlers = _gather.Count > 0 ? _gather.ToArray() : Array.Empty<IMessageHandler>();
            _byId.Add(id, handlers);
            return handlers;
        }

        private readonly struct Entry
        {
            public Entry(ushort id, bool everyId, IMessageHandler handler)
            {
                Id = id;
                EveryId = everyId;
                Handler = handler;
            }

            public ushort Id { get; }

            public bool EveryId { get; }

            public IMessageHandler Handler { get; }
        }
    }
}

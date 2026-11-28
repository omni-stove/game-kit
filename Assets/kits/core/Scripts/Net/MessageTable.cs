using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Net
{
    // 届くたびに作らずに上書きするので、返したインスタンスの中身は次に Read するまでしか保証しない。
    // 受け取る種類を向きごとに分けた表を作るのは、相手が送るはずの無い種類を読まずに断るため。
    // 予約済みの Id を表と別に受けるのは、後から足す種類の Id を同じ番号を別々に選んでぶつからないよう先に押さえ、
    // まだ読まない版のメッセージを知らない Id と分けて断るため。型を足して表に載せた後も予約から消さなくてよい。
    public sealed class MessageTable
    {
        private readonly Dictionary<ushort, IMessage> _byId = new Dictionary<ushort, IMessage>();
        private readonly HashSet<ushort> _reserved;
        private readonly MessageReader _reader = new MessageReader(Array.Empty<byte>());

        public MessageTable(IEnumerable<IMessage> messages)
            : this(messages, Array.Empty<ushort>())
        {
        }

        public MessageTable(IEnumerable<IMessage> messages, IEnumerable<ushort> reserved)
        {
            if (messages == null)
            {
                throw new ArgumentNullException(nameof(messages));
            }

            if (reserved == null)
            {
                throw new ArgumentNullException(nameof(reserved));
            }

            foreach (var message in messages)
            {
                if (message == null)
                {
                    throw new ArgumentException("messages must not contain null", nameof(messages));
                }

                if (_byId.ContainsKey(message.Id))
                {
                    throw new ArgumentException(
                        "two messages share id " + message.Id.ToString(CultureInfo.InvariantCulture), nameof(messages));
                }

                _byId.Add(message.Id, message);
            }

            _reserved = new HashSet<ushort>(reserved);
        }

        public int Count => _byId.Count;

        public bool IsReserved(ushort id)
        {
            return _reserved.Contains(id);
        }

        public bool TryGet(ushort id, out IMessage message)
        {
            return _byId.TryGetValue(id, out message);
        }

        public IMessage Read(ArraySegment<byte> data)
        {
            var reader = _reader;
            reader.Reset(data);
            var id = reader.ReadMessageId();
            if (!_byId.TryGetValue(id, out var message))
            {
                if (IsReserved(id))
                {
                    throw new MessageReadException(
                        "message id " + id.ToString(CultureInfo.InvariantCulture) + " is reserved and not read by this version yet");
                }

                throw new MessageReadException("message id " + id.ToString(CultureInfo.InvariantCulture) + " is not accepted here");
            }

            reader.ReadMessageBody(message);
            reader.ExpectEnd();
            return message;
        }
    }
}

using System;
using System.Globalization;

namespace GameKit.Net
{
    // 表に載せた Id と型が食い違うのは組み立ての誤りなので、黙って捨てずに投げて気づかせる。
    public sealed class MessageHandler<TMessage> : IMessageHandler
        where TMessage : class, IMessage
    {
        private readonly Action<ConnectionId, TMessage> _handle;

        public MessageHandler(Action<ConnectionId, TMessage> handle)
        {
            _handle = handle ?? throw new ArgumentNullException(nameof(handle));
        }

        public void Handle(ConnectionId connection, IMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (!(message is TMessage typed))
            {
                throw new InvalidOperationException(
                    "message id " + message.Id.ToString(CultureInfo.InvariantCulture) + " is a " + message.GetType().Name
                    + ", not the " + typeof(TMessage).Name + " its handler takes");
            }

            _handle(connection, typed);
        }
    }
}

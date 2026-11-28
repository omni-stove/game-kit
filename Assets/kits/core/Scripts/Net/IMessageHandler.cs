namespace GameKit.Net
{
    // message は表 (MessageTable) が種類ごとに使い回す入れ物なので、呼ばれている間だけ読み、持ち続けない。
    public interface IMessageHandler
    {
        void Handle(ConnectionId connection, IMessage message);
    }
}

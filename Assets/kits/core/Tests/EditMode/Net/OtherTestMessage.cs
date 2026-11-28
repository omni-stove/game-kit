namespace GameKit.Net.Tests
{
    // 表に載せた Id と扱い手の型が食い違うときを確かめるための、TestMessage と別の型。
    internal sealed class OtherTestMessage : IMessage
    {
        public OtherTestMessage(ushort id)
        {
            Id = id;
        }

        public ushort Id { get; }

        public byte Version => 1;

        public void Write(MessageWriter writer)
        {
        }

        public void Read(MessageReader reader)
        {
        }
    }
}

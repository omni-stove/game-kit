namespace GameKit.Net.Tests
{
    // ゲームのメッセージの代わり。Id を作るときに選べるので、1 つの型で表の別々の種類になれる。
    internal sealed class TestMessage : IMessage
    {
        public const byte CurrentVersion = 2;

        public TestMessage(ushort id)
        {
            Id = id;
        }

        public ushort Id { get; }

        public byte Version => CurrentVersion;

        public int Value { get; set; }

        public void Write(MessageWriter writer)
        {
            writer.WriteInt32(Value);
        }

        public void Read(MessageReader reader)
        {
            Value = reader.ReadInt32();
        }
    }
}

namespace GameKit.Net
{
    // 理由の長さの上限を作るときに受けるのは、切断理由の形 (DisconnectReasons の接頭辞など) がゲームごとに違い、収まる長さも違うため。
    public sealed class ServerDisconnectingMessage : IMessage
    {
        public const byte CurrentVersion = 1;

        private readonly int _maxReasonBytes;

        public ServerDisconnectingMessage(int maxReasonBytes)
        {
            _maxReasonBytes = ConnectionReasonLimit.Check(maxReasonBytes, nameof(maxReasonBytes));
        }

        public ushort Id => ConnectionMessageIds.ServerDisconnecting;

        public byte Version => CurrentVersion;

        public int MaxReasonBytes => _maxReasonBytes;

        public string Reason { get; set; } = "";

        public void Write(MessageWriter writer)
        {
            writer.WriteString(Reason, _maxReasonBytes);
        }

        public void Read(MessageReader reader)
        {
            Reason = reader.ReadString(_maxReasonBytes, Reason);
        }
    }
}

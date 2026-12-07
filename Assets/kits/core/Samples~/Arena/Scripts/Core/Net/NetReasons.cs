namespace GameKit.Samples.Arena.Core.Net
{
    // 切断の理由。画面の文でなくキーにするのは、ゲームが文の表を引いて自分の言葉で出せるようにするため。
    public static class NetReasons
    {
        public const string ConnectionKey = "game-kit-arena-2";

        public const string ProtocolMismatch = "arena:rejected:protocol-mismatch";
        public const string RoomFull = "arena:rejected:room-full";
        public const string UnknownPart = "arena:rejected:unknown-part";
        public const string UnknownRobot = "arena:rejected:unknown-robot";
        public const string UnknownStage = "arena:rejected:unknown-stage";
        public const string BadMessage = "arena:rejected:bad-message";
        public const string Left = "arena:left";
    }
}

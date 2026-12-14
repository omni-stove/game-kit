namespace GameKit.Net
{
    // どのゲームでも同じ番号で接続をやり取りするので、古い版のクライアントがつないでも版の違いを読めて断れる。
    public static class ConnectionMessageIds
    {
        public const ushort ConnectRequest = 1;
        public const ushort ConnectAccepted = 2;
        public const ushort ConnectRejected = 3;
        public const ushort ServerDisconnecting = 4;
        // 5・6 は読む型が無いが、別の種類に使い回すと前のビルドの相手と同じ番号で中身が食い違うので空けておく
        public const ushort NetStatsProbe = 5;
        public const ushort NetStatsEcho = 6;
        public const ushort AntiCheatToServer = 7;
        public const ushort AntiCheatToClient = 8;
    }
}

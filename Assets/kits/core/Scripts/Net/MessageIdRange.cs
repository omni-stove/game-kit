namespace GameKit.Net
{
    // 後から足しても既存の Id を動かさないよう、送る向きと種類ごとに範囲を分ける
    // (接続 1-15、クライアントからの入力と要求 16-47、状態 48-63、サーバーからのイベント 64-)。
    // 0 は読み違えた空のデータと見分けがつかないので、どの種類にも使わない。
    public static class MessageIdRange
    {
        public const ushort FirstConnection = 1;
        public const ushort LastConnection = 15;
        public const ushort FirstRequest = 16;
        public const ushort LastRequest = 47;
        public const ushort FirstState = 48;
        public const ushort LastState = 63;
        public const ushort FirstEvent = 64;

        public static MessageIdKind KindOf(ushort id)
        {
            if (id < FirstConnection)
            {
                return MessageIdKind.None;
            }

            if (id <= LastConnection)
            {
                return MessageIdKind.Connection;
            }

            if (id <= LastRequest)
            {
                return MessageIdKind.Request;
            }

            return id <= LastState ? MessageIdKind.State : MessageIdKind.Event;
        }
    }
}

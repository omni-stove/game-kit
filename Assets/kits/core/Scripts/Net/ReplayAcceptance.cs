using System;

namespace GameKit.Net
{
    // 承認メッセージのうち、記録のヘッダーに要る欄だけ。値の妥当性は ReplayHeader が確かめる。
    public readonly struct ReplayAcceptance
    {
        public ReplayAcceptance(string map, int tickRate, int playerId)
        {
            Map = map;
            TickRate = tickRate;
            PlayerId = playerId;
        }

        public string Map { get; }

        public int TickRate { get; }

        public int PlayerId { get; }
    }

    // 届いた知らせが承認なら欄を読んで true を返す。承認でなければ false を返し、読めない承認は MessageReadException を投げてよい。
    // payload は通信路の受信用の配列なので、返した後に持ち続けない。
    public delegate bool ReplayAcceptanceReader(ArraySegment<byte> payload, out ReplayAcceptance acceptance);
}

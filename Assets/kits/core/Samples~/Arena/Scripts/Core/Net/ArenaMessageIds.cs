using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 番号は core の MessageIdRange の向きと種類の範囲から選ぶ。
    public static class ArenaMessageIds
    {
        public const ushort GuestHello = MessageIdRange.FirstRequest;
        public const ushort GuestInput = MessageIdRange.FirstRequest + 1;
        public const ushort Snapshot = MessageIdRange.FirstState;
        public const ushort MatchStart = MessageIdRange.FirstEvent;
        public const ushort MatchEnded = MessageIdRange.FirstEvent + 1;
    }
}

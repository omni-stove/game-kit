using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 決着は落ちない届け方で別に送る。スナップショットだけに載せると、最後の 1 つが落ちたときに入った側の決着が遅れるか食い違うため。
    public sealed class MatchEndedMessage : IMessage
    {
        public ushort Id => ArenaMessageIds.MatchEnded;

        public byte Version => 1;

        // 引き分けなら null。
        public Side? Winner { get; set; }

        public void Write(MessageWriter writer)
        {
            writer.WriteByte(WinnerWire.Of(Winner));
        }

        public void Read(MessageReader reader)
        {
            Winner = WinnerWire.Read(reader);
        }
    }
}

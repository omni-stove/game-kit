using GameKit.Net;

namespace Arena.Core.Net
{
    // 入った側の入力。落ちてよい届け方で送るので、順の入れ替わりを Sequence で、届いたスナップショットを AckTick で知らせる。
    public sealed class GuestInputMessage : IMessage
    {
        public ushort Id => ArenaMessageIds.GuestInput;

        public byte Version => 1;

        public int Sequence { get; set; }

        // 最後に受け取って揃ったスナップショットの tick。まだ無ければ SnapshotHistory.NoTick。
        public int AckTick { get; set; } = SnapshotHistory<ArenaSnapshot>.NoTick;

        public InputFrame Input { get; set; }

        public void Write(MessageWriter writer)
        {
            writer.WriteInt32(Sequence);
            writer.WriteInt32(AckTick);
            writer.WriteVector2(Input.Move);
            writer.WriteByte(InputBits.Of(Input));
        }

        public void Read(MessageReader reader)
        {
            Sequence = reader.ReadInt32AtLeast(0, "input sequence");
            AckTick = reader.ReadInt32AtLeast(SnapshotHistory<ArenaSnapshot>.NoTick, "acknowledged tick");
            var move = reader.ReadFiniteVector2("move");
            var bits = reader.ReadByteBelow(InputBits.Limit, "input buttons");
            Input = InputBits.Frame(move, bits);
        }
    }
}

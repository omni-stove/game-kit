using System;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // ArenaSnapshot を 1 つのメッセージとして運ぶ。送る側は Snapshot に送るものを、受ける側は読み込む入れ物を入れておく。
    public sealed class SnapshotMessage : IMessage
    {
        public ushort Id => ArenaMessageIds.Snapshot;

        public byte Version => 1;

        public ArenaSnapshot Snapshot { get; set; } = new ArenaSnapshot();

        public void Write(MessageWriter writer)
        {
            (Snapshot ?? throw new InvalidOperationException("no snapshot to write")).Write(writer);
        }

        public void Read(MessageReader reader)
        {
            Snapshot ??= new ArenaSnapshot();
            Snapshot.Read(reader);
        }
    }
}

using GameKit.Net;

namespace Arena.Core.Net
{
    // 入った側が、つながった直後に自分の機体の組を部屋を立てた側へ送る。
    public sealed class GuestHelloMessage : IMessage
    {
        public ushort Id => ArenaMessageIds.GuestHello;

        public byte Version => 1;

        // 見た目と名前を引く robots.json の id。
        public string RobotId { get; set; } = string.Empty;

        public Loadout Loadout { get; set; } = new Loadout();

        public void Write(MessageWriter writer)
        {
            LoadoutWire.Write(writer, RobotId, Loadout);
        }

        public void Read(MessageReader reader)
        {
            Loadout = LoadoutWire.Read(reader, out var robotId);
            RobotId = robotId;
        }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 入った側が、つながった直後に自分の機体の組を部屋を立てた側へ送る。
    public sealed class GuestHelloMessage : IMessage
    {
        public ushort Id => ArenaMessageIds.GuestHello;

        // 2 から組を枠の id とパーツの id の組で送る。
        public byte Version => 2;

        // 見た目と名前を引く robots.json の id。
        public string RobotId { get; set; } = string.Empty;

        // 枠の id とパーツの id の組。
        public IReadOnlyList<EquippedItem> Loadout { get; set; } = Array.Empty<EquippedItem>();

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

using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 部屋を立てた側が入った側の組を受け入れたら、自分の組とステージと送る速さを返し、試合を始める。
    public sealed class MatchStartMessage : IMessage
    {
        public const int MaxTickRate = 240;

        public ushort Id => ArenaMessageIds.MatchStart;

        // 2 から組を枠の id とパーツの id の組で送る。
        public byte Version => 2;

        public string StageId { get; set; } = string.Empty;

        public string HostRobotId { get; set; } = string.Empty;

        // 部屋を立てた側の枠の id とパーツの id の組。
        public IReadOnlyList<EquippedItem> HostLoadout { get; set; } = Array.Empty<EquippedItem>();

        // 部屋を立てた側が 1 秒に送るスナップショットの数。入った側は補間と入力を送る速さにも使う。
        public int TickRate { get; set; }

        public void Write(MessageWriter writer)
        {
            if (TickRate < 1 || TickRate > MaxTickRate)
            {
                throw new InvalidOperationException("the tick rate must be 1-" + MaxTickRate + " (got " + TickRate + ")");
            }

            writer.WriteString(StageId ?? string.Empty, LoadoutWire.MaxIdBytes);
            LoadoutWire.Write(writer, HostRobotId, HostLoadout);
            writer.WriteUInt16((ushort)TickRate);
        }

        public void Read(MessageReader reader)
        {
            StageId = reader.ReadString(LoadoutWire.MaxIdBytes, null);
            HostLoadout = LoadoutWire.Read(reader, out var robotId);
            HostRobotId = robotId;
            var rate = reader.ReadUInt16();
            if (rate < 1 || rate > MaxTickRate)
            {
                throw new MessageReadException("the tick rate must be 1-" + MaxTickRate + " (got " + rate + ")");
            }

            TickRate = rate;
        }
    }
}

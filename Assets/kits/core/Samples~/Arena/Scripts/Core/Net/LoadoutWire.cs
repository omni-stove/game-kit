using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 互いの組を能力でなく枠の id とパーツの id の組で送るのは、受け手が自分の parts.json で組み直し、知らない id を見分けて断れるようにするため。
    public static class LoadoutWire
    {
        public const int MaxIdBytes = 128;

        // 1 バイトで数を送るので、それより多い枠は送れない。
        public const int MaxEntries = byte.MaxValue;

        public static void Write(MessageWriter writer, string robotId, IReadOnlyList<EquippedItem> equipped)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (equipped == null)
            {
                throw new ArgumentNullException(nameof(equipped));
            }

            if (equipped.Count > MaxEntries)
            {
                throw new InvalidOperationException("at most " + MaxEntries + " slots can be sent (got " + equipped.Count + ")");
            }

            writer.WriteString(robotId ?? string.Empty, MaxIdBytes);
            writer.WriteByte((byte)equipped.Count);
            foreach (var entry in equipped)
            {
                if (entry == null)
                {
                    throw new ArgumentException("equipped must not contain null", nameof(equipped));
                }

                writer.WriteString(entry.SlotId, MaxIdBytes);
                writer.WriteString(entry.ItemId, MaxIdBytes);
            }
        }

        // 空の id や UUID でないパーツの id は、組み直す前に壊れた電文として断る。
        public static IReadOnlyList<EquippedItem> Read(MessageReader reader, out string robotId)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            robotId = reader.ReadString(MaxIdBytes, null);
            var count = reader.ReadByte();
            var equipped = new EquippedItem[count];
            for (var i = 0; i < count; i++)
            {
                var slotId = reader.ReadString(MaxIdBytes, null);
                var itemId = reader.ReadString(MaxIdBytes, null);
                try
                {
                    equipped[i] = new EquippedItem(slotId, itemId);
                }
                catch (ArgumentException e)
                {
                    throw new MessageReadException("equipped entry " + i + " is not a slot and part id: " + e.Message);
                }
            }

            return equipped;
        }
    }
}

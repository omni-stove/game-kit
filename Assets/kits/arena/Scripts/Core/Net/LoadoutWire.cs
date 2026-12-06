using System;
using GameKit.Net;

namespace Arena.Core.Net
{
    // 互いの組を能力でなく part id で送るのは、受け手が自分の parts.json で組み直し、知らない id を見分けて断れるようにするため。
    public static class LoadoutWire
    {
        public const int MaxIdBytes = 128;

        public static void Write(MessageWriter writer, string robotId, Loadout loadout)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (loadout == null)
            {
                throw new ArgumentNullException(nameof(loadout));
            }

            writer.WriteString(robotId ?? string.Empty, MaxIdBytes);
            foreach (var slot in PartSlots.All)
            {
                writer.WriteString(loadout.IdOf(slot), MaxIdBytes);
            }
        }

        public static Loadout Read(MessageReader reader, out string robotId)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            robotId = reader.ReadString(MaxIdBytes, null);
            var frame = reader.ReadString(MaxIdBytes, null);
            var legs = reader.ReadString(MaxIdBytes, null);
            var gun = reader.ReadString(MaxIdBytes, null);
            var bomb = reader.ReadString(MaxIdBytes, null);
            var pod = reader.ReadString(MaxIdBytes, null);
            return new Loadout(frame, legs, gun, bomb, pod);
        }
    }
}

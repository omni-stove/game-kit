using System;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // Side の値をそのまま送らず陣営 (Alpha・Bravo) の番号で送るのは、両方の画面で同じ陣営を勝ちにするのに、Side の id の振り方に頼らないため。
    // 部屋を立てた側は Alpha、入った側は Bravo なので、送る値は以前の 1 機目・2 機目と同じになる。
    public static class WinnerWire
    {
        public const byte None = 0;
        public const byte Alpha = 1;
        public const byte Bravo = 2;

        public static byte Of(Side? winner)
        {
            if (!winner.HasValue)
            {
                return None;
            }

            if (!winner.Value.TryGetTeam(out var team))
            {
                throw new ArgumentOutOfRangeException(nameof(winner), winner, "the side is neither Alpha nor Bravo");
            }

            return team == Team.Alpha ? Alpha : Bravo;
        }

        public static Side? Read(MessageReader reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            return SideOf(reader.ReadByteBelow(Bravo + 1, "winner"));
        }

        public static Side? SideOf(byte value)
        {
            switch (value)
            {
                case None:
                    return null;
                case Alpha:
                    return Side.Alpha;
                case Bravo:
                    return Side.Bravo;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), value, "the winner must be 0-2");
            }
        }
    }
}
